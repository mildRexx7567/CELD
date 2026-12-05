using Npgsql;

namespace CELD.Api.Tests;

public static class TestDatabase
{
    public static string GetConnectionString()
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

        var isDevelopment =
            connection.Host ==
            "ep-plain-bonus-bdw2489m.c-8.us-east-2.aws.neon.tech"
            && connection.Database == "neondb";

        var isLocalTest =
            (connection.Host == "localhost" ||
             connection.Host == "127.0.0.1")
            && connection.Database == "celd_test";

        if (!isDevelopment && !isLocalTest)
        {
            throw new InvalidOperationException(
                "Unsafe database connection. Tests are blocked.");
        }

        return connectionString;
    }
}
