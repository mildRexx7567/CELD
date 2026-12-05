using CELD.Application.Lending;
using CELD.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;

namespace CELD.Api.Tests;

public sealed class ReservationOwnershipTests
    : IClassFixture<CeldApiFactory>
{
    private readonly CeldApiFactory _factory;

    public ReservationOwnershipTests(CeldApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> LoginAsync(
        string username,
        string passwordVariable)
    {
        var client = _factory.CreateClient();

        var password =
            Environment.GetEnvironmentVariable(passwordVariable);

        Assert.False(string.IsNullOrWhiteSpace(password));

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { username, password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        var token = body.GetProperty("token").GetString();

        Assert.False(string.IsNullOrWhiteSpace(token));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    [Fact]
    public async Task Student_OnlySeesOwnReservations()
    {
        using var client = await LoginAsync(
            "student1",
            "CELD_TEST_STUDENT_PASSWORD");

        var response =
            await client.GetAsync("/api/reservations");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var reservations =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.NotEmpty(reservations.EnumerateArray());

        foreach (var reservation in reservations.EnumerateArray())
        {
            Assert.Equal(
                "999000001",
                reservation.GetProperty("studentNumber").GetString());
        }
    }

    [Fact]
    public async Task Student_CannotBypassOwnershipUsingFilter()
    {
        using var client = await LoginAsync(
            "student1",
            "CELD_TEST_STUDENT_PASSWORD");

        var response = await client.GetAsync(
            "/api/reservations?studentNumber=999000002");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var reservations =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.NotEmpty(reservations.EnumerateArray());

        foreach (var reservation in reservations.EnumerateArray())
        {
            Assert.Equal(
                "999000001",
                reservation.GetProperty("studentNumber").GetString());
        }
    }

    [Fact]
    public async Task Student_CannotAccessAnotherStudentsReservation()
    {
        using var admin = await LoginAsync(
            "admin",
            "CELD_TEST_ADMIN_PASSWORD");

        using var student = await LoginAsync(
            "student1",
            "CELD_TEST_STUDENT_PASSWORD");

        var response = await admin.GetAsync(
            "/api/reservations?studentNumber=999000002");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var reservations =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.NotEmpty(reservations.EnumerateArray());

        var reservation = reservations.EnumerateArray().First();

        Assert.Equal(
            "999000002",
            reservation.GetProperty("studentNumber").GetString());

        var reservationId =
            reservation.GetProperty("id").GetGuid();

        var adminResponse = await admin.GetAsync(
            $"/api/reservations/{reservationId}");

        Assert.Equal(
            HttpStatusCode.OK,
            adminResponse.StatusCode);

        var studentResponse = await student.GetAsync(
            $"/api/reservations/{reservationId}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            studentResponse.StatusCode);
    }

    [Fact]
    public async Task Student_CannotSpoofStudentNumberWhenCreatingReservation()
    {
        using var student = await LoginAsync(
            "student1",
            "CELD_TEST_STUDENT_PASSWORD");

        using var admin = await LoginAsync(
            "admin",
            "CELD_TEST_ADMIN_PASSWORD");

        var start = DateTime.UtcNow.AddDays(120);

        var response = await student.PostAsJsonAsync(
            "/api/reservations",
            new
            {
                equipmentItemId = Guid.Parse(
                    "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbe"),
                studentNumber = "999000002",
                reservedFromUtc = start,
                reservedUntilUtc = start.AddHours(2)
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var reservation = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        var reservationId =
            reservation.GetProperty("id").GetGuid();

        try
        {
            Assert.Equal(
                "999000001",
                reservation.GetProperty("studentNumber").GetString());

            var persisted = await admin.GetAsync(
                $"/api/reservations/{reservationId}");

            Assert.Equal(HttpStatusCode.OK, persisted.StatusCode);

            var saved = await persisted.Content
                .ReadFromJsonAsync<JsonElement>();

            Assert.Equal(
                "999000001",
                saved.GetProperty("studentNumber").GetString());
        }
        finally
        {
            var cancel = await student.DeleteAsync(
                $"/api/reservations/{reservationId}");

            Assert.Equal(
                HttpStatusCode.NoContent,
                cancel.StatusCode);
        }
    }

    [Fact]
    public async Task Student_CannotCancelAnotherStudentsReservation()
    {
        using var admin = await LoginAsync(
            "admin",
            "CELD_TEST_ADMIN_PASSWORD");

        using var student = await LoginAsync(
            "student1",
            "CELD_TEST_STUDENT_PASSWORD");

        var response = await admin.GetAsync(
            "/api/reservations?studentNumber=999000002");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var reservations = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.NotEmpty(reservations.EnumerateArray());

        var reservation = reservations.EnumerateArray().First();

        var reservationId =
            reservation.GetProperty("id").GetGuid();

        var cancel = await student.DeleteAsync(
            $"/api/reservations/{reservationId}");

        Assert.Equal(HttpStatusCode.NotFound, cancel.StatusCode);

        var persisted = await admin.GetAsync(
            $"/api/reservations/{reservationId}");

        Assert.Equal(HttpStatusCode.OK, persisted.StatusCode);

        var saved = await persisted.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            reservation.GetProperty("status").GetString(),
            saved.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Staff_CannotCancelReservation()
    {
        using var admin = await LoginAsync(
            "admin",
            "CELD_TEST_ADMIN_PASSWORD");

        var response = await admin.DeleteAsync(
            $"/api/reservations/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }


    [Theory]
    [InlineData("student1", "CELD_TEST_STUDENT_PASSWORD", "999000001",
                "student2", "CELD_TEST_STUDENT2_PASSWORD", "999000002")]
    [InlineData("student2", "CELD_TEST_STUDENT2_PASSWORD", "999000002",
                "student1", "CELD_TEST_STUDENT_PASSWORD", "999000001")]
    public async Task Students_CannotAccessOrCancelEachOthersReservations(
        string username,
        string passwordVariable,
        string studentNumber,
        string otherUsername,
        string otherPasswordVariable,
        string otherStudentNumber)
    {
        using var student = await LoginAsync(
            username, passwordVariable);

        using var otherStudent = await LoginAsync(
            otherUsername, otherPasswordVariable);

        var ownResponse = await student.GetAsync(
            "/api/reservations");

        Assert.Equal(HttpStatusCode.OK, ownResponse.StatusCode);

        var ownReservations = await ownResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.NotEmpty(ownReservations.EnumerateArray());

        Assert.All(ownReservations.EnumerateArray(), r =>
            Assert.Equal(
                studentNumber,
                r.GetProperty("studentNumber").GetString()));

        var otherResponse = await otherStudent.GetAsync(
            "/api/reservations");

        Assert.Equal(HttpStatusCode.OK, otherResponse.StatusCode);

        var otherReservations = await otherResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.NotEmpty(otherReservations.EnumerateArray());

        Assert.All(otherReservations.EnumerateArray(), r =>
            Assert.Equal(
                otherStudentNumber,
                r.GetProperty("studentNumber").GetString()));

        var target = otherReservations.EnumerateArray()
            .First(r => r.GetProperty("status").GetString() == "Reserved");

        var reservationId = target.GetProperty("id").GetGuid();

        var filtered = await student.GetAsync(
            $"/api/reservations?studentNumber={otherStudentNumber}");

        Assert.Equal(HttpStatusCode.OK, filtered.StatusCode);

        var filteredReservations = await filtered.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.NotEmpty(filteredReservations.EnumerateArray());

        Assert.All(filteredReservations.EnumerateArray(), r =>
            Assert.Equal(
                studentNumber,
                r.GetProperty("studentNumber").GetString()));

        var forbiddenRead = await student.GetAsync(
            $"/api/reservations/{reservationId}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            forbiddenRead.StatusCode);

        var forbiddenCancel = await student.DeleteAsync(
            $"/api/reservations/{reservationId}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            forbiddenCancel.StatusCode);

        var ownerRead = await otherStudent.GetAsync(
            $"/api/reservations/{reservationId}");

        Assert.Equal(HttpStatusCode.OK, ownerRead.StatusCode);

        var persisted = await ownerRead.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            "Reserved",
            persisted.GetProperty("status").GetString());

        Assert.Equal(
            otherStudentNumber,
            persisted.GetProperty("studentNumber").GetString());
    }


    [Theory]
    [InlineData(false, 404)]
    [InlineData(true, 400)]
    public async Task RejectedReservation_DoesNotPersist(
        bool invalidPeriod,
        int expectedStatus)
    {
        using var student = await LoginAsync(
            "student1",
            "CELD_TEST_STUDENT_PASSWORD");

        var options = new DbContextOptionsBuilder<CELDDbContext>()
            .UseNpgsql(TestDatabase.GetConnectionString())
            .Options;

        await using var db = new CELDDbContext(options);

        var reservationsBefore =
            await db.Reservations.CountAsync();

        var eventsBefore =
            await db.ReservationEvents.CountAsync();

        var equipmentId = invalidPeriod
            ? Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbe")
            : Guid.NewGuid();

        var start = DateTime.UtcNow.AddDays(1);

        var response = await student.PostAsJsonAsync(
            "/api/reservations",
            new
            {
                equipmentItemId = equipmentId,
                studentNumber = "999000001",
                reservedFromUtc = start,
                reservedUntilUtc = invalidPeriod
                    ? start.AddHours(-1)
                    : start.AddHours(2)
            });

        Assert.Equal(
            expectedStatus,
            (int)response.StatusCode);

        Assert.Equal(
            reservationsBefore,
            await db.Reservations.CountAsync());

        Assert.Equal(
            eventsBefore,
            await db.ReservationEvents.CountAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Database_RejectsInvalidReservationReference(
        bool missingEquipment)
    {
        using var student = await LoginAsync(
            "student1",
            "CELD_TEST_STUDENT_PASSWORD");

        var options = new DbContextOptionsBuilder<CELDDbContext>()
            .UseNpgsql(TestDatabase.GetConnectionString())
            .Options;

        await using var db = new CELDDbContext(options);

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        var equipmentId = missingEquipment
            ? Guid.NewGuid()
            : await db.EquipmentItems
                .Where(e => !db.Reservations.Any(r =>
                    r.EquipmentItemId == e.Id &&
                    (r.Status == ReservationStatus.Reserved ||
                     r.Status == ReservationStatus.CheckedOut)))
                .Select(e => e.Id)
                .FirstAsync();

        var studentNumber = missingEquipment
            ? "999000001"
            : Guid.NewGuid().ToString("N");

        var reservationId = Guid.NewGuid();
        var start = DateTime.UtcNow.AddDays(1);

        var reservation = new Reservation(
            reservationId,
            equipmentId,
            studentNumber,
            start,
            start.AddHours(2));

        db.Reservations.Add(reservation);

        var exception =
            await Assert.ThrowsAsync<DbUpdateException>(
                () => db.SaveChangesAsync());

        var postgres =
            Assert.IsType<PostgresException>(
                exception.InnerException);

        Assert.Equal("23503", postgres.SqlState);

        Assert.Equal(
            missingEquipment
                ? "FK_Reservations_EquipmentItems_EquipmentItemId"
                : "FK_Reservations_Students_StudentNumber",
            postgres.ConstraintName);

        await transaction.RollbackAsync();

        db.ChangeTracker.Clear();

        Assert.False(await db.Reservations.AnyAsync(
            r => r.Id == reservationId));
    }

}
