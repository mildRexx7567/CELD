using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace CELD.Api.Tests;

public sealed class CeldApiFactory
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        var connectionString =
            Environment.GetEnvironmentVariable(
                "ConnectionStrings__CELD");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Test database connection is not configured.");
        }

        var connection =
            new NpgsqlConnectionStringBuilder(connectionString);

        if (connection.Host !=
            "ep-plain-bonus-bdw2489m.c-8.us-east-2.aws.neon.tech")
        {
            throw new InvalidOperationException(
                "Tests must use the development database.");
        }

        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((context, config) =>
        {
            config.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["DatabaseProvider"] = "PostgreSQL",
                    ["ConnectionStrings:CELD"] = connectionString,
                    ["Seed:Enabled"] = "false"
                });
        });
    }
}
