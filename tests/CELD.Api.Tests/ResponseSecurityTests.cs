using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CELD.Api.Tests;

public sealed class ResponseSecurityTests
    : IClassFixture<CeldApiFactory>
{
    private readonly CeldApiFactory _factory;

    public ResponseSecurityTests(CeldApiFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("/api/equipment", HttpStatusCode.OK)]
    [InlineData("/api/status", HttpStatusCode.OK)]
    [InlineData("/api/students", HttpStatusCode.Unauthorized)]
    [InlineData(
        "/api/equipment/00000000-0000-0000-0000-000000000000",
        HttpStatusCode.NotFound)]
    public async Task ApiResponse_DisablesCaching(
        string path,
        HttpStatusCode expectedStatus)
    {
        using var client = TestHttpClient.Create(_factory);
        using var response = await client.GetAsync(path);

        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore == true);
    }

    [Fact]
    public async Task AuthenticatedResponse_DisablesCaching()
    {
        using var client = TestHttpClient.Create(_factory);

        var password = Environment.GetEnvironmentVariable(
            "CELD_TEST_ADMIN_PASSWORD");

        Assert.False(string.IsNullOrWhiteSpace(password));

        using var login = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                username = "admin",
                password
            });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.True(login.Headers.CacheControl?.NoStore == true);

        using var response = await client.GetAsync(
            "/api/students");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore == true);
    }
}