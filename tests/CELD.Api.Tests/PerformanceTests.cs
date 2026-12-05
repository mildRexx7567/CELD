using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;
using Xunit.Abstractions;

namespace CELD.Api.Tests;

public sealed class PerformanceTests
    : IClassFixture<CeldApiFactory>
{
    private readonly CeldApiFactory _factory;
    private readonly ITestOutputHelper _output;

    public PerformanceTests(
        CeldApiFactory factory,
        ITestOutputHelper output)
    {
        _factory = factory;
        _output = output;
    }

    [Fact]
    public async Task Equipment_ConcurrentRequests_MeetsPerformanceTarget()
    {
        using var client = _factory.CreateClient();

        var password = Environment.GetEnvironmentVariable(
            "CELD_TEST_ADMIN_PASSWORD");

        Assert.False(string.IsNullOrWhiteSpace(password));

        var login = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { username = "admin", password });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var body = await login.Content
            .ReadFromJsonAsync<JsonElement>();

        var token = body.GetProperty("token").GetString();

        Assert.False(string.IsNullOrWhiteSpace(token));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        // Warm-up request
        using var warmup = await client.GetAsync("/api/equipment");

        Assert.Equal(HttpStatusCode.OK, warmup.StatusCode);

        const int requestCount = 20;

        var totalTimer = Stopwatch.StartNew();

        var tasks = Enumerable.Range(0, requestCount)
            .Select(async _ =>
            {
                var timer = Stopwatch.StartNew();

                using var response = await client.GetAsync(
                    "/api/equipment");

                timer.Stop();

                return new
                {
                    Status = response.StatusCode,
                    Milliseconds = timer.Elapsed.TotalMilliseconds
                };
            });

        var results = await Task.WhenAll(tasks);

        totalTimer.Stop();

        var times = results
            .Select(r => r.Milliseconds)
            .OrderBy(t => t)
            .ToArray();

        var average = times.Average();
        var maximum = times.Max();

        var p95 = times[
            (int)Math.Ceiling(times.Length * 0.95) - 1];

        var throughput = requestCount /
            totalTimer.Elapsed.TotalSeconds;

        _output.WriteLine("=== CELD PERFORMANCE REPORT ===");
        _output.WriteLine($"Requests: {requestCount}");
        _output.WriteLine($"Successful: {results.Count(r =>
            r.Status == HttpStatusCode.OK)}");
        _output.WriteLine($"Average: {average:F2} ms");
        _output.WriteLine($"P95: {p95:F2} ms");
        _output.WriteLine($"Maximum: {maximum:F2} ms");
        _output.WriteLine($"Throughput: {throughput:F2} requests/sec");
        _output.WriteLine($"Total: {totalTimer.Elapsed.TotalSeconds:F2} s");

        Assert.All(results, r =>
            Assert.Equal(HttpStatusCode.OK, r.Status));

        Assert.True(p95 < 5000,
            $"P95 exceeded 5000 ms: {p95:F2} ms");
    }
}
