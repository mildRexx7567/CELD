using System.Net;
using System.Text.Json;
using CELD.Application.Equipment;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace CELD.Api.Tests;

public sealed class ExceptionSecurityTests
    : IClassFixture<CeldApiFactory>
{
    private readonly CeldApiFactory _factory;

    public ExceptionSecurityTests(CeldApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task UnexpectedException_ReturnsSafeResponse()
    {
        const string internalMessage =
            "CELD_INTERNAL_ERROR_TEST_MARKER";

        using var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IEquipmentService>();

                services.AddScoped<IEquipmentService>(_ =>
                    throw new InvalidOperationException(
                        internalMessage));
            });
        });

        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            "/api/equipment");

        Assert.Equal(
            HttpStatusCode.InternalServerError,
            response.StatusCode);

        Assert.True(
            response.Headers.CacheControl?.NoStore == true);

        var body = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain(internalMessage, body);
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.DoesNotContain("StackTrace", body);

        using var json = JsonDocument.Parse(body);

        Assert.Equal(
            "An unexpected server error occurred.",
            json.RootElement.GetProperty("message").GetString());

        Assert.False(string.IsNullOrWhiteSpace(
            json.RootElement.GetProperty("traceId").GetString()));
    }
}