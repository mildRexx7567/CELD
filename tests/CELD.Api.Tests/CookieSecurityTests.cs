using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace CELD.Api.Tests;

public sealed class CookieSecurityTests
    : IClassFixture<CeldApiFactory>
{
    private readonly CeldApiFactory _factory;

    public CookieSecurityTests(CeldApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpResponseMessage> LoginAsync(
        HttpClient client)
    {
        var password = Environment.GetEnvironmentVariable(
            "CELD_TEST_ADMIN_PASSWORD");

        Assert.False(string.IsNullOrWhiteSpace(password));

        return await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                username = "admin",
                password
            });
    }

    private static string GetSessionCookie(
        HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return Assert.Single(
            response.Headers.GetValues("Set-Cookie")
                .Where(x => x.StartsWith("celd_session=")));
    }

    [Fact]
    public async Task Login_IssuesHttpOnlyCookie()
    {
        using var client = TestHttpClient.Create(_factory);
        using var response = await LoginAsync(client);

        var cookie = GetSessionCookie(response).ToLowerInvariant();

        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.Contains("path=/", cookie);
        Assert.Contains("max-age=28800", cookie);
    }

    [Fact]
    public async Task Login_DoesNotExposeTokenInJson()
    {
        using var client = TestHttpClient.Create(_factory);
        using var response = await LoginAsync(client);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.False(body.TryGetProperty("token", out _));
        Assert.Equal("Staff", body.GetProperty("role").GetString());
    }

    [Fact]
    public async Task Me_ValidCookie_ReturnsIdentity()
    {
        using var client = TestHttpClient.Create(_factory);
        using var login = await LoginAsync(client);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal("admin", body.GetProperty("username").GetString());
        Assert.Equal("Staff", body.GetProperty("role").GetString());
    }

    [Fact]
    public async Task Me_WithoutCookie_Returns401()
    {
        using var client = TestHttpClient.Create(_factory);
        using var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_InvalidCookie_Returns401()
    {
        using var client = TestHttpClient.Create(_factory);

        client.DefaultRequestHeaders.TryAddWithoutValidation(
            "Cookie", "celd_session=" + new string('0', 64));

        using var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithoutCsrfHeader_Returns403()
    {
        using var client = TestHttpClient.Create(_factory);

        client.DefaultRequestHeaders.Remove("X-CELD-CSRF");

        using var response = await LoginAsync(client);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Login_UntrustedOrigin_Returns403()
    {
        using var client = TestHttpClient.Create(_factory);

        client.DefaultRequestHeaders.Remove("Origin");
        client.DefaultRequestHeaders.Add(
            "Origin", "https://untrusted.example");

        using var response = await LoginAsync(client);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Logout_WithoutCsrf_DoesNotRevokeSession()
    {
        using var client = TestHttpClient.Create(_factory);
        using var login = await LoginAsync(client);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        client.DefaultRequestHeaders.Remove("X-CELD-CSRF");

        using var logout = await client.PostAsync(
            "/api/auth/logout", null);

        Assert.Equal(HttpStatusCode.Forbidden, logout.StatusCode);

        using var me = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task Logout_RevokedCookieCannotBeReused()
    {
        using var client = TestHttpClient.Create(_factory);
        using var login = await LoginAsync(client);

        var cookie = GetSessionCookie(login).Split(';')[0];

        using var logout = await client.PostAsync(
            "/api/auth/logout", null);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        using var replay = _factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                HandleCookies = false,
                AllowAutoRedirect = false
            });

        replay.DefaultRequestHeaders.TryAddWithoutValidation(
            "Cookie", cookie);

        using var response = await replay.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ValidBearerWithoutCookie_IsRejected()
    {
        using var client = TestHttpClient.Create(_factory);
        using var login = await LoginAsync(client);

        var cookie = GetSessionCookie(login).Split(';')[0];
        var token = cookie.Substring("celd_session=".Length);

        using var legacyClient = _factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                HandleCookies = false,
                AllowAutoRedirect = false
            });

        legacyClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", token);

        using var response = await legacyClient.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
