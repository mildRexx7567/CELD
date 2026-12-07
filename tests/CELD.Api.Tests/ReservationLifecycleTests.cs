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
        var client = TestHttpClient.Create(_factory);

        var password = Environment.GetEnvironmentVariable(
            isStudent ? "CELD_TEST_STUDENT_PASSWORD" : "CELD_TEST_ADMIN_PASSWORD");

        Assert.False(string.IsNullOrWhiteSpace(password));

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { username = isStudent ? "student1" : "admin", password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.False(body.TryGetProperty("token", out _));

        Assert.Contains(
            response.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith("celd_session="));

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
        using var publicClient = TestHttpClient.Create(_factory);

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

        Assert.NotNull(reservation.CreatedAtUtc);

        var createdEvent = Assert.Single(
            events, e => e.EventType.ToString() == "Created");

        Assert.Equal(
            reservation.CreatedAtUtc.Value,
            createdEvent.OccurredAtUtc);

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

    [Fact]
    public async Task Student_CanReserveFourItemsAndCheckoutThree()
    {
        using var admin = await LoginAsync();
        using var student = await LoginAsync(true);
        using var publicClient = TestHttpClient.Create(_factory);

        var response = await publicClient.GetAsync(
            "/api/equipment/availability");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var items = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        var equipmentIds = items.EnumerateArray()
            .Where(x => x.GetProperty("isAvailable").GetBoolean())
            .Select(x => x.GetProperty("equipmentItemId").GetGuid())
            .Take(4)
            .ToArray();

        Assert.Equal(4, equipmentIds.Length);

        var reservations = new List<(Guid Id, Guid EquipmentId)>();
        var loans = new Dictionary<Guid, Guid>();
        var start = DateTime.UtcNow.AddDays(1);

        try
        {
            foreach (var equipmentId in equipmentIds)
            {
                var id = await CreateReservationAsync(
                    student, equipmentId, start);

                reservations.Add((id, equipmentId));

                await VerifyAvailabilityAsync(equipmentId, false);
            }

            Assert.Equal(4, reservations.Count);

            foreach (var reservation in reservations.Take(3))
            {
                var checkout = await admin.PostAsJsonAsync(
                    "/api/lending/checkout",
                    new
                    {
                        reservationId = reservation.Id,
                        equipmentItemId = reservation.EquipmentId,
                        studentNumber = "999000001"
                    });

                Assert.Equal(HttpStatusCode.OK, checkout.StatusCode);

                var body = await checkout.Content
                    .ReadFromJsonAsync<JsonElement>();

                loans.Add(
                    reservation.Id,
                    body.GetProperty("id").GetGuid());

                await VerifyAvailabilityAsync(
                    reservation.EquipmentId, false);
            }

            Assert.Equal(3, loans.Count);

            await VerifyReservationConflictAsync(
                student, equipmentIds[0], start.AddDays(2));
        }
        finally
        {
            foreach (var reservation in reservations)
            {
                if (loans.TryGetValue(reservation.Id, out var loanId))
                {
                    var returned = await admin.PostAsync(
                        $"/api/lending/{loanId}/return", null);

                    Assert.Equal(
                        HttpStatusCode.OK, returned.StatusCode);
                }
                else
                {
                    var cancelled = await student.DeleteAsync(
                        $"/api/reservations/{reservation.Id}");

                    Assert.Equal(
                        HttpStatusCode.NoContent, cancelled.StatusCode);
                }
            }
        }

        foreach (var reservation in reservations)
        {
            await VerifyAvailabilityAsync(
                reservation.EquipmentId, true);

            if (loans.ContainsKey(reservation.Id))
            {
                await VerifyAuditAsync(
                    reservation.Id,
                    "Returned",
                    "Created",
                    "CheckedOut",
                    "Returned");
            }
            else
            {
                await VerifyAuditAsync(
                    reservation.Id,
                    "Cancelled",
                    "Created",
                    "Cancelled");
            }
        }
    }


    [Fact]
    public async Task Reservation_CreatedAt_MatchesAudit()
    {
        using var student = await LoginAsync(true);

        var equipmentId = Guid.Parse(
            "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbe");

        var before = DateTime.UtcNow.AddSeconds(-5);

        var response = await student.PostAsJsonAsync(
            "/api/reservations",
            new
            {
                equipmentItemId = equipmentId,
                studentNumber = "999000001",
                reservedFromUtc = DateTime.UtcNow.AddDays(1),
                reservedUntilUtc = DateTime.UtcNow.AddDays(1).AddHours(2)
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        var id = body.GetProperty("id").GetGuid();

        try
        {
            var createdAt = body.GetProperty("createdAtUtc")
                .GetDateTime();

            Assert.Equal(DateTimeKind.Utc, createdAt.Kind);

            Assert.InRange(
                createdAt, before, DateTime.UtcNow.AddSeconds(5));

            var detail = await student.GetAsync(
                $"/api/reservations/{id}");

            Assert.Equal(HttpStatusCode.OK, detail.StatusCode);

            var detailBody = await detail.Content
                .ReadFromJsonAsync<JsonElement>();

            var persistedDate = detailBody
                .GetProperty("createdAtUtc").GetDateTime();

            Assert.InRange(
                Math.Abs((createdAt - persistedDate).Ticks),
                0L, 10L);

            var history = await student.GetAsync(
                $"/api/reservations/{id}/events");

            Assert.Equal(HttpStatusCode.OK, history.StatusCode);

            var events = await history.Content
                .ReadFromJsonAsync<JsonElement>();

            var created = Assert.Single(events.EnumerateArray());

            Assert.Equal(
                "Created",
                created.GetProperty("eventType").GetString());

            Assert.Equal(
                "student1",
                created.GetProperty("actorUsername").GetString());

            Assert.Equal(
                persistedDate,
                created.GetProperty("occurredAtUtc").GetDateTime());
        }
        finally
        {
            var cancelled = await student.DeleteAsync(
                $"/api/reservations/{id}");

            Assert.Equal(
                HttpStatusCode.NoContent, cancelled.StatusCode);
        }
    }

    [Fact]
    public async Task Reservation_StatusFilter_ReturnsMatchingItems()
    {
        using var admin = await LoginAsync();
        using var student = await LoginAsync(true);

        var equipmentId = Guid.Parse(
            "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbe");

        var id = await CreateReservationAsync(
            student, equipmentId, DateTime.UtcNow.AddDays(1));

        try
        {
            foreach (var client in new[] { admin, student })
            {
                var response = await client.GetAsync(
                    "/api/reservations?status=Reserved");

                Assert.Equal(HttpStatusCode.OK, response.StatusCode);

                var items = await response.Content
                    .ReadFromJsonAsync<JsonElement>();

                Assert.Contains(items.EnumerateArray(), x =>
                    x.GetProperty("id").GetGuid() == id);

                Assert.All(items.EnumerateArray(), x =>
                    Assert.Equal("Reserved",
                        x.GetProperty("status").GetString()));

                var returned = await client.GetAsync(
                    "/api/reservations?status=Returned");

                Assert.Equal(HttpStatusCode.OK, returned.StatusCode);

                var returnedItems = await returned.Content
                    .ReadFromJsonAsync<JsonElement>();

                Assert.DoesNotContain(returnedItems.EnumerateArray(), x =>
                    x.GetProperty("id").GetGuid() == id);

                Assert.All(returnedItems.EnumerateArray(), x =>
                    Assert.Equal("Returned",
                        x.GetProperty("status").GetString()));
            }
        }
        finally
        {
            var cancelled = await student.DeleteAsync(
                $"/api/reservations/{id}");

            Assert.Equal(
                HttpStatusCode.NoContent, cancelled.StatusCode);
        }

        var cancelledList = await student.GetAsync(
            "/api/reservations?status=Cancelled");

        Assert.Equal(HttpStatusCode.OK, cancelledList.StatusCode);

        var cancelledItems = await cancelledList.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Contains(cancelledItems.EnumerateArray(), x =>
            x.GetProperty("id").GetGuid() == id);
    }

    [Fact]
    public async Task Reservation_InvalidStatusFilter_Returns400()
    {
        using var admin = await LoginAsync();

        foreach (var status in new[] { "Invalid", "0", "999" })
        {
            var response = await admin.GetAsync(
                $"/api/reservations?status={status}");

            Assert.Equal(
                HttpStatusCode.BadRequest, response.StatusCode);
        }
    }

    [Fact]
    public async Task Reservation_EventHistory_EnforcesOwnership()
    {
        using var admin = await LoginAsync();
        using var student = await LoginAsync(true);
        using var anonymous = TestHttpClient.Create(_factory);
        using var otherStudent = TestHttpClient.Create(_factory);

        var password = Environment.GetEnvironmentVariable(
            "CELD_TEST_STUDENT2_PASSWORD");

        Assert.False(string.IsNullOrWhiteSpace(password));

        var login = await otherStudent.PostAsJsonAsync(
            "/api/auth/login",
            new { username = "student2", password });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var loginBody = await login.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.False(loginBody.TryGetProperty("token", out _));

        Assert.Contains(
            login.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith("celd_session="));

        var equipmentId = Guid.Parse(
            "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbe");

        var id = await CreateReservationAsync(
            student, equipmentId, DateTime.UtcNow.AddDays(1));

        try
        {
            var url = $"/api/reservations/{id}/events";

            var ownerResponse = await student.GetAsync(url);
            var staffResponse = await admin.GetAsync(url);
            var otherResponse = await otherStudent.GetAsync(url);
            var anonymousResponse = await anonymous.GetAsync(url);

            Assert.Equal(HttpStatusCode.OK, ownerResponse.StatusCode);
            Assert.Equal(HttpStatusCode.OK, staffResponse.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, otherResponse.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);

            var missing = await admin.GetAsync(
                $"/api/reservations/{Guid.NewGuid()}/events");

            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        }
        finally
        {
            var cancelled = await student.DeleteAsync(
                $"/api/reservations/{id}");

            Assert.Equal(
                HttpStatusCode.NoContent, cancelled.StatusCode);
        }

        var history = await student.GetAsync(
            $"/api/reservations/{id}/events");

        Assert.Equal(HttpStatusCode.OK, history.StatusCode);

        var body = await history.Content
            .ReadFromJsonAsync<JsonElement>();

        var events = body.EnumerateArray().ToArray();

        Assert.Equal(
            new[] { "Created", "Cancelled" },
            events.Select(x =>
                x.GetProperty("eventType").GetString()).ToArray());

        Assert.True(
            events[0].GetProperty("occurredAtUtc").GetDateTime() <=
            events[1].GetProperty("occurredAtUtc").GetDateTime());

        Assert.All(events, x =>
            Assert.Equal("student1",
                x.GetProperty("actorUsername").GetString()));
    }
}
