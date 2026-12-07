namespace CELD.Api.Tests;

internal static class TestHttpClient
{
    public static HttpClient Create(CeldApiFactory factory)
    {
        var client = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing
                .WebApplicationFactoryClientOptions
            {
                HandleCookies = true,
                AllowAutoRedirect = false
            });

        client.DefaultRequestHeaders.Add(
            "Origin",
            "http://localhost:5173");

        client.DefaultRequestHeaders.Add(
            "X-CELD-CSRF",
            "1");

        return client;
    }
}
