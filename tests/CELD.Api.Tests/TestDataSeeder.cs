using CELD.Api.Security;
using CELD.Application.Lending;
using CELD.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace CELD.Api.Tests;

public static class TestDataSeeder
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    private static bool _initialized;

    public static async Task InitializeAsync(
        IServiceProvider services)
    {
        var connection = new NpgsqlConnectionStringBuilder(
            TestDatabase.GetConnectionString());

        if ((connection.Host != "localhost" &&
             connection.Host != "127.0.0.1") ||
             connection.Database != "celd_test")
        {
            throw new InvalidOperationException(
                "Automatic seeding is restricted to celd_test.");
        }

        await Gate.WaitAsync();

        try
        {
            if (_initialized)
            {
                return;
            }

            using var scope = services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<CELDDbContext>();

            await db.Database.MigrateAsync();

            if (!await db.Students.AnyAsync(
                s => s.StudentNumber == "999000001"))
            {
                db.Students.Add(new Student(
                    "999000001",
                    "Juan",
                    "Prueba",
                    "juan.prueba@example.com"));
            }

            if (!await db.Students.AnyAsync(
                s => s.StudentNumber == "999000002"))
            {
                db.Students.Add(new Student(
                    "999000002",
                    "Pedro",
                    "Prueba",
                    "pedro.prueba@example.com"));
            }

            await db.SaveChangesAsync();

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["Seed:AdminPassword"] =
                            Environment.GetEnvironmentVariable(
                                "CELD_TEST_ADMIN_PASSWORD"),

                        ["Seed:StudentPassword"] =
                            Environment.GetEnvironmentVariable(
                                "CELD_TEST_STUDENT_PASSWORD"),

                        ["Seed:StudentNumber"] = "999000001",

                        ["Seed:Student2Password"] =
                            Environment.GetEnvironmentVariable(
                                "CELD_TEST_STUDENT2_PASSWORD")
                            ?? throw new InvalidOperationException(
                                "Missing second student test password."),

                        ["Seed:Student2Number"] = "999000002"
                    })
                .Build();

            await UserSeeder.SeedAsync(
                services, configuration);

            var start = DateTime.UtcNow.Date.AddDays(7);

            if (!await db.Reservations.AnyAsync(
                r => r.StudentNumber == "999000001"))
            {
                db.Reservations.Add(new Reservation(
                    Guid.NewGuid(),
                    Guid.Parse(
                        "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                    "999000001",
                    start,
                    start.AddHours(2)));
            }

            if (!await db.Reservations.AnyAsync(
                r => r.StudentNumber == "999000002"))
            {
                db.Reservations.Add(new Reservation(
                    Guid.NewGuid(),
                    Guid.Parse(
                        "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaab"),
                    "999000002",
                    start,
                    start.AddHours(2)));
            }

            await db.SaveChangesAsync();

            _initialized = true;

            Console.WriteLine(
                "CELD test database initialization completed.");
        }
        finally
        {
            Gate.Release();
        }
    }
}
