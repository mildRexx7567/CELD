using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;
using CELD.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CELD.Api.Tests;

public sealed class ReservationLifecycleTests
    : IClassFixture<CeldApiFactory>
{
    private readonly CeldApiFactory _factory;

    public ReservationLifecycleTests(CeldApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> LoginAsync(bool isStudent = false)
    {
        var client = _factory.CreateClient();

        var password = Environment.GetEnvironmentVariable(
            isStudent ? "CELD_TEST_STUDENT_PASSWORD" : "CELD_TEST_ADMIN_PASSWORD");

        Assert.False(string.IsNullOrWhiteSpace(password));

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { username = isStudent ? "student1" : "admin", password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        var token = body.GetProperty("token").GetString();

        Assert.False(string.IsNullOrWhiteSpace(token));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    private async Task<Guid> CreateReservationAsync(
        HttpClient client,
        Guid equipmentId,
        DateTime start)
    {
        var response = await client.PostAsJsonAsync(
            "/api/reservations",
            new
            {
                equipmentItemId = equipmentId,
                studentNumber = "999000001",
                reservedFromUtc = start,
                reservedUntilUtc = start.AddHours(2)
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            "Reserved",
            body.GetProperty("status").GetString());

        return body.GetProperty("id").GetGuid();
    }

    private async Task VerifyReservationConflictAsync(
        HttpClient student,
        Guid equipmentId,
        DateTime start)
    {
        var response = await student.PostAsJsonAsync(
            "/api/reservations",
            new
            {
                equipmentItemId = equipmentId,
                studentNumber = "999000001",
                reservedFromUtc = start,
                reservedUntilUtc = start.AddHours(2)
            });

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);
    }

    private async Task VerifyRebookingAsync(
        HttpClient student,
        Guid equipmentId,
        DateTime start)
    {
        var id = await CreateReservationAsync(
            student, equipmentId, start);

        try
        {
            await VerifyAvailabilityAsync(equipmentId, false);
        }
        finally
        {
            var cancel = await student.DeleteAsync(
                $"/api/reservations/{id}");

            Assert.Equal(
                HttpStatusCode.NoContent,
                cancel.StatusCode);
        }

        await VerifyAvailabilityAsync(equipmentId, true);

        await VerifyAuditAsync(
            id, "Cancelled", "Created", "Cancelled");
    }

    private async Task VerifyAvailabilityAsync(
        Guid equipmentId,
        bool expectedAvailability)
    {
        using var publicClient = _factory.CreateClient();

        var response = await publicClient.GetAsync(
            "/api/equipment/availability");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var items = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        var item = Assert.Single(
            items.EnumerateArray(), x =>
                x.GetProperty("equipmentItemId").GetGuid()
                    == equipmentId);

        Assert.Equal(
            expectedAvailability,
            item.GetProperty("isAvailable").GetBoolean());
    }

    private async Task VerifyAuditAsync(
        Guid reservationId,
        string expectedStatus,
        params string[] expectedEvents)
    {
        var connectionString =
            TestDatabase.GetConnectionString();

        var options =
            new DbContextOptionsBuilder<CELDDbContext>()
                .UseNpgsql(connectionString)
                .Options;

        await using var db = new CELDDbContext(options);

        var reservation = await db.Reservations
            .SingleAsync(r => r.Id == reservationId);

        Assert.Equal(
            expectedStatus,
            reservation.Status.ToString());

        var events = await db.ReservationEvents
            .Where(e => e.ReservationId == reservationId)
            .OrderBy(e => e.OccurredAtUtc)
            .ToListAsync();

        Assert.Equal(
            expectedEvents,
            events.Select(e => e.EventType.ToString()).ToArray());

        var admin = await db.Users
            .SingleAsync(u => u.Username == "admin");

        var student = await db.Users
            .SingleAsync(u => u.Username == "student1");

        Assert.All(events, e =>
        {
            var expectedActorId =
                e.EventType.ToString() is "Created" or "Cancelled"
                    ? student.Id
                    : admin.Id;

            Assert.Equal(expectedActorId, e.ActorUserId);
            Assert.NotEqual(default(DateTime), e.OccurredAtUtc);
        });
    }

    [Fact]
    public async Task Reservation_CheckoutAndReturn_PreservesAudit()
    {
        using var client = await LoginAsync();
        using var student = await LoginAsync(true);

        var equipmentId = Guid.Parse(
            "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbe");

        var start = DateTime.UtcNow;

        var reservationId = await CreateReservationAsync(
            student, equipmentId, start);

        await VerifyAvailabilityAsync(equipmentId, false);

        await VerifyReservationConflictAsync(student, equipmentId, start.AddDays(1));

        var checkoutRequest = new
        {
            reservationId,
            equipmentItemId = equipmentId,
            studentNumber = "999000001"
        };

        var checkout = await client.PostAsJsonAsync(
            "/api/lending/checkout",
            checkoutRequest);

        Assert.Equal(HttpStatusCode.OK, checkout.StatusCode);

        await VerifyAvailabilityAsync(equipmentId, false);

        await VerifyReservationConflictAsync(student, equipmentId, start.AddDays(2));

        var loan = await checkout.Content
            .ReadFromJsonAsync<JsonElement>();

        var loanId = loan.GetProperty("id").GetGuid();

        var duplicateCheckout = await client.PostAsJsonAsync(
            "/api/lending/checkout",
            checkoutRequest);

        Assert.Equal(
            HttpStatusCode.Conflict,
            duplicateCheckout.StatusCode);

        var invalidCancel = await student.DeleteAsync(
            $"/api/reservations/{reservationId}");

        Assert.Equal(
            HttpStatusCode.Conflict,
            invalidCancel.StatusCode);

        var returned = await client.PostAsync(
            $"/api/lending/{loanId}/return", null);

        Assert.Equal(HttpStatusCode.OK, returned.StatusCode);

        await VerifyAvailabilityAsync(equipmentId, true);

        var duplicateReturn = await client.PostAsync(
            $"/api/lending/{loanId}/return", null);

        Assert.Equal(
            HttpStatusCode.Conflict,
            duplicateReturn.StatusCode);

        await VerifyAuditAsync(
            reservationId,
            "Returned",
            "Created",
            "CheckedOut",
            "Returned");

        await VerifyRebookingAsync(student, equipmentId, start.AddDays(3));
    }

    [Fact]
    public async Task Reservation_Cancel_PreservesAudit()
    {
        using var client = await LoginAsync();
        using var student = await LoginAsync(true);

        var equipmentId = Guid.Parse(
            "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbe");

        var start = DateTime.UtcNow.AddDays(30);

        var reservationId = await CreateReservationAsync(
            student, equipmentId, start);

        await VerifyAvailabilityAsync(equipmentId, false);

        var cancel = await student.DeleteAsync(
            $"/api/reservations/{reservationId}");

        Assert.Equal(
            HttpStatusCode.NoContent,
            cancel.StatusCode);

        await VerifyAvailabilityAsync(equipmentId, true);

        var duplicateCancel = await student.DeleteAsync(
            $"/api/reservations/{reservationId}");

        Assert.Equal(
            HttpStatusCode.Conflict,
            duplicateCancel.StatusCode);

        await VerifyAuditAsync(
            reservationId,
            "Cancelled",
            "Created",
            "Cancelled");

        await VerifyRebookingAsync(student, equipmentId, start.AddDays(3));
    }
}
