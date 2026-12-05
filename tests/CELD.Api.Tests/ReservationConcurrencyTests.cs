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

    private async Task<HttpClient> LoginAsync()
    {
        var client = _factory.CreateClient();

        var password = Environment.GetEnvironmentVariable(
            "CELD_TEST_STUDENT_PASSWORD");

        Assert.False(string.IsNullOrWhiteSpace(password));

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { username = "student1", password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        var token = body.GetProperty("token").GetString();

        Assert.False(string.IsNullOrWhiteSpace(token));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConcurrentReservations_OnlyOneSucceeds(
        bool differentDates)
    {
        using var clientA = await LoginAsync();
        using var clientB = await LoginAsync();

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
            studentNumber = "999000001",
            reservedFromUtc = secondStart,
            reservedUntilUtc = secondEnd
        };

        var responses = await Task.WhenAll(
            clientA.PostAsJsonAsync("/api/reservations", requestA),
            clientB.PostAsJsonAsync("/api/reservations", requestB));

        try
        {
            Assert.Single(responses,
                r => r.StatusCode == HttpStatusCode.OK);

            Assert.Single(responses,
                r => r.StatusCode == HttpStatusCode.Conflict);

            var connectionString =
                TestDatabase.GetConnectionString();

            var options =
                new DbContextOptionsBuilder<CELDDbContext>()
                    .UseNpgsql(connectionString)
                    .Options;

            await using var db = new CELDDbContext(options);

            var count = await db.Reservations.CountAsync(r =>
                r.EquipmentItemId == equipmentId &&
                (r.Status == ReservationStatus.Reserved ||
                 r.Status == ReservationStatus.CheckedOut));

            Assert.Equal(1, count);
        }
        finally
        {
            foreach (var response in responses)
            {
                if (response.StatusCode == HttpStatusCode.OK)
                {
                    var body = await response.Content
                        .ReadFromJsonAsync<JsonElement>();

                    var id = body.GetProperty("id").GetGuid();

                    var cancel = await clientA.DeleteAsync(
                        $"/api/reservations/{id}");

                    Assert.Equal(
                        HttpStatusCode.NoContent,
                        cancel.StatusCode);
                }
            }
        }
    }
}
