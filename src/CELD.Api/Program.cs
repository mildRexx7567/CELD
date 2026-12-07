using System.Security.Claims;

using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using CELD.Api.Security;
using CELD.Application.User;
using CELD.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using CELD.Application.Equipment;
using CELD.Infrastructure.Equipment;
using CELD.Application.Lending;
using CELD.Infrastructure.Lending;
using CELD.Api.Contracts.Students;
using CELD.Api.Contracts.Reservations;
using CELD.Api.Contracts.Lending;
using CELD.Api.Contracts.Equipment;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy
            .WithOrigins(
                "https://celd.vercel.app",
                "http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    options.AddPolicy("login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = builder.Environment.IsEnvironment("Testing") ? 1000 : 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var connectionString =
    builder.Configuration.GetConnectionString("CELD");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'CELD' is not configured.");
}

var databaseProvider =
    builder.Configuration["DatabaseProvider"] ?? "SqlServer";

builder.Services.AddDbContext<CELDDbContext>(options =>
{
    if (databaseProvider.Equals(
        "PostgreSQL",
        StringComparison.OrdinalIgnoreCase))
    {
        options.UseNpgsql(connectionString);
    }
    else
    {
        options.UseSqlServer(connectionString);
    }
});

builder.Services.AddScoped<
    IEquipmentService,
    EfEquipmentService>();

builder.Services.AddScoped<
    IStudentService,
    EfStudentService>();

builder.Services.AddScoped<
    IReservationService,
    EfReservationService>();

builder.Services.AddScoped<
    ILendingService,
    EfLendingService>();

builder.Services.AddScoped<PasswordService>();
builder.Services.AddScoped<SessionService>();
builder.Services.AddScoped<AuthService>();

builder.Services
    .AddAuthentication("Session")
    .AddScheme<AuthenticationSchemeOptions,
        SessionAuthenticationHandler>("Session", _ => { });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(
        "StudentOnly",
        policy => policy.RequireRole("Student"));

    options.AddPolicy("StaffOnly", policy =>
        policy.RequireRole("Staff"));

    options.AddPolicy("StaffOrStudent", policy =>
        policy.RequireRole("Staff", "Student"));

    options.FallbackPolicy =
        new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireRole("Staff", "Student")
            .Build();
});

var app = builder.Build();

if (args.Contains("--seed-users", StringComparer.Ordinal))
{
    if (!app.Configuration.GetValue<bool>("Seed:Enabled"))
    {
        throw new InvalidOperationException(
            "User initialization is disabled.");
    }

    await UserSeeder.SeedAsync(
        app.Services,
        app.Configuration);

    await app.DisposeAsync();
    return;
}

if (app.Environment.IsDevelopment() &&
    app.Configuration.GetValue<bool>("Seed:Enabled"))
{
    await UserSeeder.SeedAsync(
        app.Services,
        app.Configuration);
}

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode =
            StatusCodes.Status500InternalServerError;

        context.Response.Headers["Cache-Control"] =
            "no-store";

        await context.Response.WriteAsJsonAsync(new
        {
            Message = "An unexpected server error occurred.",
            TraceId = context.TraceIdentifier
        });
    });
});

app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["Cache-Control"] =
                "no-store";

            return Task.CompletedTask;
        });
    }

    await next(context);
});

app.UseRouting();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.Use(async (context, next) =>
{
    var method = context.Request.Method;

    var safeMethod =
        HttpMethods.IsGet(method) ||
        HttpMethods.IsHead(method) ||
        HttpMethods.IsOptions(method);

    if (!safeMethod)
    {
        var origin =
            context.Request.Headers["Origin"].ToString();

        var csrf =
            context.Request.Headers["X-CELD-CSRF"].ToString();

        var allowedOrigin =
            origin == "https://celd.vercel.app" ||
            ((app.Environment.IsDevelopment() ||
              app.Environment.IsEnvironment("Testing")) &&
             origin == "http://localhost:5173");

        if (!allowedOrigin || csrf != "1")
        {
            context.Response.StatusCode =
                StatusCodes.Status403Forbidden;

            await context.Response.WriteAsJsonAsync(new
            {
                Error = "CSRF validation failed."
            });

            return;
        }
    }

    await next(context);
});

CookieOptions SessionCookieOptions() => new()
{
    HttpOnly = true,
    Secure = !app.Environment.IsDevelopment()
             && !app.Environment.IsEnvironment("Testing"),
    SameSite = SameSiteMode.Strict,
    Path = "/",
    MaxAge = TimeSpan.FromHours(8),
    IsEssential = true
};

app.MapPost("/api/auth/logout", async (
    HttpContext context,
    SessionService sessions) =>
{
    var token = context.Request.Cookies["celd_session"];

    if (string.IsNullOrWhiteSpace(token))
        return Results.Unauthorized();

    await sessions.RevokeAsync(token);

    context.Response.Cookies.Delete(
        "celd_session",
        SessionCookieOptions());

    context.Response.Headers["Cache-Control"] = "no-store";

    return Results.NoContent();
}).RequireAuthorization();

app.MapPost("/api/auth/login", async (
    HttpContext context,
    LoginRequest request,
    AuthService authService,
    SessionService sessions) =>
{
    context.Response.Headers["Cache-Control"] = "no-store";

    var result = await authService.LoginAsync(request);

    if (result is null)
        return Results.Unauthorized();

    var previousToken =
        context.Request.Cookies["celd_session"];

    if (!string.IsNullOrWhiteSpace(previousToken))
        await sessions.RevokeAsync(previousToken);

    context.Response.Cookies.Append(
        "celd_session",
        result.Token,
        SessionCookieOptions());

    return Results.Ok(new
    {
        result.Username,
        result.Role,
        result.StudentNumber
    });
}).RequireRateLimiting("login")
  .AllowAnonymous();

app.MapGet("/api/auth/me", (HttpContext context) =>
{
    context.Response.Headers["Cache-Control"] = "no-store";

    return Results.Ok(new
    {
        Username = context.User.Identity?.Name,
        Role = context.User.FindFirstValue(ClaimTypes.Role),
        StudentNumber =
            context.User.FindFirstValue("StudentNumber")
    });
}).RequireAuthorization("StaffOrStudent");


app.MapGet(
    "/api/status",
    async (
        CELDDbContext db,
        CancellationToken cancellationToken) =>
    {
        await db.Database
            .ExecuteSqlRawAsync(
                "SELECT 1",
                cancellationToken);

        return Results.Ok(new
        {
            Api = "OK",
            Database = "OK"
        });
    }).AllowAnonymous();

app.MapGet(
    "/api/equipment",
    async (
        string? name,
        Guid? categoryId,
        IEquipmentService equipmentService,
        CancellationToken cancellationToken) =>
    {
        var equipment =
            await equipmentService.ListAsync(
                new EquipmentSearchFilter(
                    null,
                    name,
                    categoryId),
                cancellationToken);

        return Results.Ok(equipment);
    }).AllowAnonymous();

app.MapGet(
    "/api/equipment/{id:guid}",
    async (
        Guid id,
        IEquipmentService equipmentService,
        CancellationToken cancellationToken) =>
    {
        var equipment =
            await equipmentService.GetAsync(
                id,
                cancellationToken);

        if (equipment is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(equipment);
    }).AllowAnonymous();

app.MapGet(
    "/api/students",
    async (
        IStudentService studentService,
        CancellationToken cancellationToken) =>
    {
        var students =
            await studentService.ListAsync(
                new StudentSearchFilter(
                    null,
                    null,
                    null),
                cancellationToken);

        return Results.Ok(
            students.Select(
                x => new StudentResponse(
                    x.StudentNumber,
                    x.FirstName,
                    x.LastName,
                    x.Email)));
    }).RequireAuthorization("StaffOnly");

app.MapPost(
    "/api/students",
    async (
        CreateStudentRequest request,
        IStudentService studentService,
        CancellationToken cancellationToken) =>
    {
        var student =
            await studentService.CreateAsync(
                new CreateStudentCommand(
                    request.StudentNumber,
                    request.FirstName,
                    request.LastName,
                    request.Email),
                cancellationToken);

        return Results.Ok(
            new StudentResponse(
                student.StudentNumber,
                student.FirstName,
                student.LastName,
                student.Email));
    }).RequireAuthorization("StaffOnly");

app.MapGet(
    "/api/reservations",
    async (
        HttpContext context,
        Guid? equipmentItemId,
        string? studentNumber,
        string? status,
        IReservationService reservationService,
        CancellationToken cancellationToken) =>
    {
        if (context.User.IsInRole("Student"))
        {
            studentNumber = context.User
                .FindFirst("StudentNumber")?.Value;

            if (string.IsNullOrWhiteSpace(studentNumber))
                return Results.Forbid();
        }

        ReservationStatus? statusFilter = null;

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<ReservationStatus>(
                    status, true, out var parsedStatus) ||
                !Enum.IsDefined(parsedStatus) ||
                !string.Equals(
                    parsedStatus.ToString(),
                    status,
                    StringComparison.OrdinalIgnoreCase))
            {
                return Results.BadRequest(new
                {
                    Message = "Invalid reservation status."
                });
            }

            statusFilter = parsedStatus;
        }

        var reservations =
            await reservationService.ListAsync(
                new ReservationSearchFilter(
                    equipmentItemId,
                    studentNumber,
                    statusFilter),
                cancellationToken);

        return Results.Ok(
            reservations.Select(
                x => new ReservationResponse(
                    x.Id,
                    x.EquipmentItemId,
                    x.StudentNumber,
                    x.ReservedFromUtc,
                    x.ReservedUntilUtc,
                    x.Status,
                    x.CreatedAtUtc)));
    }).RequireAuthorization("StaffOrStudent");

app.MapGet(
    "/api/reservations/{id:guid}",
    async (
        HttpContext context,
        Guid id,
        IReservationService reservationService,
        CancellationToken cancellationToken) =>
    {
        var reservation =
            await reservationService.GetAsync(
                id,
                cancellationToken);

        if (reservation is null)
        {
            return Results.NotFound();
        }

        if (context.User.IsInRole("Student"))
        {
            var studentNumber = context.User
                .FindFirst("StudentNumber")?.Value;

            if (string.IsNullOrWhiteSpace(studentNumber) ||
                reservation.StudentNumber != studentNumber)
                return Results.NotFound();
        }

        return Results.Ok(
            new ReservationResponse(
                reservation.Id,
                reservation.EquipmentItemId,
                reservation.StudentNumber,
                reservation.ReservedFromUtc,
                reservation.ReservedUntilUtc,
                    reservation.Status,
                    reservation.CreatedAtUtc));
    }).RequireAuthorization("StaffOrStudent");

app.MapPost(
    "/api/reservations",
    async (
        HttpContext context,
        CreateReservationRequest request,
        IReservationService reservationService,
        CancellationToken cancellationToken) =>
    {
        if (!Guid.TryParse(
                context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                out var actorUserId) ||
            actorUserId == Guid.Empty)
        {
            return Results.Forbid();
        }


        var studentNumber = context.User
            .FindFirst("StudentNumber")?.Value;

        if (string.IsNullOrWhiteSpace(studentNumber))
            return Results.Forbid();

        if (request.ReservedFromUtc.Kind != DateTimeKind.Utc ||
            request.ReservedUntilUtc.Kind != DateTimeKind.Utc ||
            request.ReservedFromUtc >= request.ReservedUntilUtc)
        {
            return Results.BadRequest(new
            {
                Message = "Invalid reservation period. Use UTC dates and ensure end is after start."
            });
        }

        try
        {
            var reservation =
                await reservationService.CreateAsync(
                    new CreateReservationCommand(
                        request.EquipmentItemId,
                        studentNumber,
                        request.ReservedFromUtc,
                        request.ReservedUntilUtc, actorUserId),
                    cancellationToken);

            return Results.Ok(
                new ReservationResponse(
                    reservation.Id,
                    reservation.EquipmentItemId,
                    reservation.StudentNumber,
                    reservation.ReservedFromUtc,
                    reservation.ReservedUntilUtc,
                    reservation.Status,
                    reservation.CreatedAtUtc));
        }
            catch (KeyNotFoundException ex)
        {
            return Results.NotFound(new
            {
                Message = ex.Message
            });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new
            {
                Message = ex.Message
            });
        }
        catch (ReservationConflictException ex)
        {
            return Results.Conflict(new
            {
                Message = ex.Message
            });
        }
    }).RequireAuthorization("StudentOnly");

app.MapGet(
    "/api/reservations/{id:guid}/events",
    async (
        HttpContext context,
        Guid id,
        IReservationService reservationService,
        CancellationToken cancellationToken) =>
    {
        var reservation = await reservationService.GetAsync(
            id,
            cancellationToken);

        if (reservation is null)
        {
            return Results.NotFound();
        }

        if (context.User.IsInRole("Student"))
        {
            var studentNumber = context.User
                .FindFirst("StudentNumber")?.Value;

            if (string.IsNullOrWhiteSpace(studentNumber) ||
                reservation.StudentNumber != studentNumber)
            {
                return Results.NotFound();
            }
        }

        var events = await reservationService.ListEventsAsync(
            id,
            cancellationToken);

        return Results.Ok(events);
    }).RequireAuthorization("StaffOrStudent");

app.MapGet(
    "/api/lending",
    async (
        ILendingService lendingService,
        CancellationToken cancellationToken) =>
    {
        var transactions =
            await lendingService.ListAsync(
                cancellationToken);

        return Results.Ok(
            transactions.Select(
                x => new LendingTransactionResponse(
                    x.Id,
                    x.EquipmentItemId,
                    x.StudentNumber,
                    x.CheckedOutUtc,
                    x.ReturnedUtc,
                    x.ReservationId)));
    }).RequireAuthorization("StaffOnly");

app.MapPost(
    "/api/lending/checkout",
    async (
        CheckoutEquipmentRequest request,
        ILendingService lendingService,
        HttpContext context,
        CancellationToken cancellationToken) =>
    {
        if (!Guid.TryParse(
                context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                out var actorUserId) ||
            actorUserId == Guid.Empty)
        {
            return Results.Forbid();
        }


        try
        {
            var transaction = await lendingService.CheckoutAsync(
                new CheckoutEquipmentCommand(
                    request.EquipmentItemId,
                    request.StudentNumber,
                    request.ReservationId, actorUserId),
                cancellationToken);

            return Results.Ok(
                new LendingTransactionResponse(
                    transaction.Id,
                    transaction.EquipmentItemId,
                    transaction.StudentNumber,
                    transaction.CheckedOutUtc,
                    transaction.ReturnedUtc,
                    transaction.ReservationId));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { Message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return Results.NotFound(new { Message = ex.Message });
        }
        catch (ReservationConflictException ex)
        {
            return Results.Conflict(new { Message = ex.Message });
        }
    }).RequireAuthorization("StaffOnly");

app.MapPost(
    "/api/lending/{id:guid}/return",
    async (
        Guid id,
        ILendingService lendingService,
        HttpContext context,
        CancellationToken cancellationToken) =>
    {
        if (!Guid.TryParse(
                context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                out var actorUserId) ||
            actorUserId == Guid.Empty)
        {
            return Results.Forbid();
        }


        try
        {
            var transaction = await lendingService.ReturnAsync(
                new ReturnEquipmentCommand(id, actorUserId),
                cancellationToken);

            if (transaction is null)
            {
                return Results.NotFound();
            }

            return Results.Ok(
                new LendingTransactionResponse(
                    transaction.Id,
                    transaction.EquipmentItemId,
                    transaction.StudentNumber,
                    transaction.CheckedOutUtc,
                    transaction.ReturnedUtc,
                    transaction.ReservationId));
        }
        catch (ReservationConflictException ex)
        {
            return Results.Conflict(new { Message = ex.Message });
        }
    }).RequireAuthorization("StaffOnly");

app.MapGet(
    "/api/equipment/availability",
    async (
        IEquipmentService equipmentService,
        CancellationToken cancellationToken) =>
    {
        var availability =
            await equipmentService
                .ListAvailabilityAsync(
                    cancellationToken);

        return Results.Ok(availability);
    }).AllowAnonymous();
    
app.MapGet(
    "/api/equipment/availability-range",
    async (
        DateTime from,
        DateTime until,
        IEquipmentService equipmentService,
        CancellationToken cancellationToken) =>
    {
        var availability =
            await equipmentService
                .ListAvailabilityAsync(
                    new EquipmentAvailabilityRangeFilter(
                        from,
                        until),
                    cancellationToken);

        return Results.Ok(
            availability);
    }).RequireAuthorization("StaffOrStudent");

app.MapDelete(
    "/api/reservations/{id:guid}",
    async (
        Guid id,
        IReservationService reservationService,
        HttpContext context,
        CancellationToken cancellationToken) =>
    {
        if (!Guid.TryParse(
                context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                out var actorUserId) ||
            actorUserId == Guid.Empty)
        {
            return Results.Forbid();
        }


        var studentNumber = context.User
            .FindFirst("StudentNumber")?.Value;

        if (string.IsNullOrWhiteSpace(studentNumber))
            return Results.Forbid();

        var reservation = await reservationService.GetAsync(
            id,
            cancellationToken);

        if (reservation is null ||
            reservation.StudentNumber != studentNumber)
        {
            return Results.NotFound();
        }

        try
        {
            var removed =
                await reservationService.CancelAsync(
                    new CancelReservationCommand(id, actorUserId),
                    cancellationToken);

            if (!removed)
            {
                return Results.NotFound();
            }

            return Results.NoContent();
        }
        catch (ReservationConflictException ex)
        {
            return Results.Conflict(new
            {
                Message = ex.Message
            });
        }
    }).RequireAuthorization("StudentOnly");

    app.MapGet(
    "/api/students/{studentNumber}/reservations",
    async (
        string studentNumber,
        IReservationService reservationService,
        CancellationToken cancellationToken) =>
    {
        var reservations =
            await reservationService
                .ListForStudentAsync(
                    studentNumber,
                    cancellationToken);

        return Results.Ok(
            reservations);
    }).RequireAuthorization("StaffOnly");
    
app.MapGet(
    "/api/equipment/{id:guid}/history",
    async (
        Guid id,
        IEquipmentService equipmentService,
        CancellationToken cancellationToken) =>
    {
        var history =
            await equipmentService
                .GetLendingHistoryAsync(
                    id,
                    cancellationToken);

        return Results.Ok(
            history);
    }).RequireAuthorization("StaffOnly");
    
    app.MapGet(
    "/api/equipment/{id:guid}/reservations",
    async (
        Guid id,
        IEquipmentService equipmentService,
        CancellationToken cancellationToken) =>
    {
        var history =
            await equipmentService
                .GetReservationHistoryAsync(
                    id,
                    cancellationToken);

        return Results.Ok(
            history);
    }).RequireAuthorization("StaffOnly");

app.MapPost(
    "/api/equipment",
    async (
        CreateEquipmentRequest request,
        IEquipmentService equipmentService,
        CancellationToken cancellationToken) =>
    {
        var equipment =
            await equipmentService.CreateAsync(
                new CreateEquipmentCommand(
                    request.AssetTag,
                    request.Name,
                    request.CategoryId),
                cancellationToken);

        return Results.Ok(
            equipment);
    }).RequireAuthorization("StaffOnly");

app.MapPatch(
    "/api/equipment/{id:guid}",
    async (
        Guid id,
        UpdateEquipmentRequest request,
        IEquipmentService equipmentService,
        CancellationToken cancellationToken) =>
    {
        var equipment =
            await equipmentService.UpdateAsync(
                new UpdateEquipmentCommand(
                    id,
                    request.AssetTag,
                    request.Name,
                    request.CategoryId),
                cancellationToken);

        if (equipment is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(
            equipment);
    }).RequireAuthorization("StaffOnly");

app.MapDelete(
    "/api/equipment/{id:guid}",
    async (
        Guid id,
        IEquipmentService equipmentService,
        CancellationToken cancellationToken) =>
    {
        var removed =
            await equipmentService.DeleteAsync(
                id,
                cancellationToken);

        if (!removed)
        {
            return Results.NotFound();
        }

        return Results.NoContent();
    }).RequireAuthorization("StaffOnly");
    
app.Run();

public partial class Program
{
}
