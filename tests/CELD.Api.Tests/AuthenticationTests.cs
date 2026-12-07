using System.Net;
using System.Net.Http.Json;

namespace CELD.Api.Tests;

public sealed class AuthenticationTests
    : IClassFixture<CeldApiFactory>
{
    private readonly HttpClient _client;

    public AuthenticationTests(CeldApiFactory factory)
    {
        _client = TestHttpClient.Create(factory);
    }

    [Fact]
    public async Task Students_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync(
            "/api/students");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Login_WithInvalidPassword_Returns401()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                username = "admin",
                password = Guid.NewGuid().ToString()
            });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Students_WithInvalidToken_Returns401()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/students");

        request.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                new string('0', 64));

        var response = await _client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Status_WithoutToken_Returns200()
    {
        var response = await _client.GetAsync(
            "/api/status");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }
}

