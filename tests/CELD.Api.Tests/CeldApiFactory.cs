using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace CELD.Api.Tests;

public sealed class CeldApiFactory
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        var connectionString =
            TestDatabase.GetConnectionString();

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

    protected override IHost CreateHost(
        IHostBuilder builder)
    {
        var connection = new NpgsqlConnectionStringBuilder(
            TestDatabase.GetConnectionString());

        var host = base.CreateHost(builder);

        var isLocalTest =
            (connection.Host == "localhost" ||
             connection.Host == "127.0.0.1")
            && connection.Database == "celd_test";

        if (isLocalTest)
        {
            try
            {
                TestDataSeeder.InitializeAsync(host.Services)
                    .GetAwaiter()
                    .GetResult();
            }
            catch
            {
                host.Dispose();
                throw;
            }
        }

        return host;
    }
}
