using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;
using CELD.Application.Lending;
using CELD.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CELD.Api.Tests;

public sealed class ReservationConcurrencyTests
    : IClassFixture<CeldApiFactory>
{
    private readonly CeldApiFactory _factory;

    public ReservationConcurrencyTests(CeldApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> LoginAsync(
        string username,
        string passwordVariable)
    {
        var client = TestHttpClient.Create(_factory);

        var password = Environment.GetEnvironmentVariable(
            passwordVariable);

        Assert.False(string.IsNullOrWhiteSpace(password));

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { username, password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(body.TryGetProperty("token", out _));

        Assert.Contains(
            response.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith("celd_session="));

        return client;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConcurrentReservations_OnlyOneSucceeds(
        bool differentDates)
    {
        using var clientA = await LoginAsync(
            "student1",
            "CELD_TEST_STUDENT_PASSWORD");

        using var clientB = await LoginAsync(
            "student2",
            "CELD_TEST_STUDENT2_PASSWORD");

        var equipmentId = Guid.Parse(
            "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbe");

        var start = DateTime.UtcNow.Date
            .AddDays(Random.Shared.Next(100, 1000))
            .AddHours(10);

        var end = start.AddHours(2);

        var secondStart = differentDates
            ? start.AddDays(1)
            : start;

        var secondEnd = secondStart.AddHours(2);

        var requestA = new
        {
            equipmentItemId = equipmentId,
            studentNumber = "999000001",
            reservedFromUtc = start,
            reservedUntilUtc = end
        };

        var requestB = new
        {
            equipmentItemId = equipmentId,
            studentNumber = "999000002",
            reservedFromUtc = secondStart,
            reservedUntilUtc = secondEnd
        };

        var clients = new[] { clientA, clientB };

        var tasks = new[]
        {
            clientA.PostAsJsonAsync("/api/reservations", requestA),
            clientB.PostAsJsonAsync("/api/reservations", requestB)
        };

        try
        {
            var responses = await Task.WhenAll(tasks);
            Assert.Single(responses,
                r => r.StatusCode == HttpStatusCode.OK);

            Assert.Single(responses,
                r => r.StatusCode == HttpStatusCode.Conflict);

            var winnerIndex =
                responses[0].StatusCode == HttpStatusCode.OK
                    ? 0 : 1;

            var expectedStudentNumber =
                winnerIndex == 0
                    ? "999000001"
                    : "999000002";

            var winnerBody = JsonSerializer.Deserialize<JsonElement>(await responses[winnerIndex]
                .Content.ReadAsStringAsync());

            var winnerId =
                winnerBody.GetProperty("id").GetGuid();

            Assert.Equal(
                expectedStudentNumber,
                winnerBody.GetProperty("studentNumber").GetString());

            var connectionString =
                TestDatabase.GetConnectionString();

            var options =
                new DbContextOptionsBuilder<CELDDbContext>()
                    .UseNpgsql(connectionString)
                    .Options;

            await using var db = new CELDDbContext(options);

            var activeReservations = await db.Reservations
                .Where(r =>
                    r.EquipmentItemId == equipmentId &&
                    (r.Status == ReservationStatus.Reserved ||
                     r.Status == ReservationStatus.CheckedOut))
                .ToListAsync();

            var saved = Assert.Single(activeReservations);

            Assert.Equal(winnerId, saved.Id);

            Assert.Equal(
                expectedStudentNumber,
                saved.StudentNumber);

            Assert.Equal(
                ReservationStatus.Reserved,
                saved.Status);

            var loserIndex = 1 - winnerIndex;

            var forbiddenCancel = await clients[loserIndex]
                .DeleteAsync($"/api/reservations/{winnerId}");

            Assert.Equal(
                HttpStatusCode.NotFound,
                forbiddenCancel.StatusCode);
        }
        finally
        {
            for (var i = 0; i < tasks.Length; i++)
            {
                if (tasks[i].IsCompletedSuccessfully &&
                    tasks[i].Result.StatusCode == HttpStatusCode.OK)
                {
                    var body = JsonSerializer.Deserialize<JsonElement>(await tasks[i].Result.Content
                        .ReadAsStringAsync());

                    var id = body.GetProperty("id").GetGuid();

                    var cancel = await clients[i].DeleteAsync(
                        $"/api/reservations/{id}");

                    Assert.Equal(
                        HttpStatusCode.NoContent,
                        cancel.StatusCode);
                }
            }
        }
    }
}
