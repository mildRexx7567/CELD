using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit.Abstractions;

namespace CELD.Api.Tests;

public sealed class SrsPerformanceTests
    : IClassFixture<CeldApiFactory>
{
    private readonly CeldApiFactory _factory;
    private readonly ITestOutputHelper _output;

    public SrsPerformanceTests(
        CeldApiFactory factory,
        ITestOutputHelper output)
    {
        _factory = factory;
        _output = output;
    }

    [Fact]
    public async Task CatalogAndReservations_MeetSrsPerformanceTarget()
    {
        using var client = TestHttpClient.Create(_factory);

        await PerformanceDataSeeder.InitializeAsync(
            _factory.Services);

        var password = Environment.GetEnvironmentVariable(
            "CELD_TEST_ADMIN_PASSWORD");

        Assert.False(string.IsNullOrWhiteSpace(password));

        using var login = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { username = "admin", password });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var catalog = await client.GetAsync(
            "/api/equipment");

        Assert.Equal(HttpStatusCode.OK, catalog.StatusCode);

        var equipment = await catalog.Content
            .ReadFromJsonAsync<JsonElement>();

        var equipmentCount = equipment.GetArrayLength();

        Assert.True(equipmentCount >= 50);

        using var history = await client.GetAsync(
            "/api/reservations");

        Assert.Equal(HttpStatusCode.OK, history.StatusCode);

        var reservations = await history.Content
            .ReadFromJsonAsync<JsonElement>();

        var historicalCount = reservations
            .EnumerateArray()
            .Count(r =>
                r.GetProperty("status").GetString()
                    is "Cancelled" or "Returned");

        Assert.True(historicalCount >= 100);

        _output.WriteLine("=== CELD SRS PERFORMANCE REPORT ===");
        _output.WriteLine("Requirement: NFR-PERF-001");
        _output.WriteLine("Acceptance criterion: AC-16");
        _output.WriteLine($"Equipment: {equipmentCount}");
        _output.WriteLine($"Historical reservations: {historicalCount}");
        _output.WriteLine("Target: 2000 ms per request");

        await MeasureAsync(client, "/api/equipment");
        await MeasureAsync(client, "/api/reservations");
    }

    private async Task MeasureAsync(
        HttpClient client,
        string endpoint)
    {
        using var warmup = await client.GetAsync(endpoint);

        Assert.Equal(HttpStatusCode.OK, warmup.StatusCode);

        await warmup.Content.ReadAsByteArrayAsync();

        var times = new List<double>();

        for (var i = 1; i <= 10; i++)
        {
            var timer = Stopwatch.StartNew();

            using var response = await client.GetAsync(endpoint);

            await response.Content.ReadAsByteArrayAsync();

            timer.Stop();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            times.Add(timer.Elapsed.TotalMilliseconds);

            _output.WriteLine(
                $"{endpoint} request {i}: " +
                $"{timer.Elapsed.TotalMilliseconds:F2} ms");
        }

        _output.WriteLine($"Endpoint: {endpoint}");
        _output.WriteLine($"Average: {times.Average():F2} ms");
        _output.WriteLine($"Minimum: {times.Min():F2} ms");
        _output.WriteLine($"Maximum: {times.Max():F2} ms");

        Assert.True(
            times.Max() <= 2000,
            $"{endpoint} exceeded 2000 ms: {times.Max():F2} ms");
    }
}
