using CELD.Application.Equipment;
using CELD.Application.Lending;
using CELD.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace CELD.Api.Tests;

internal static class PerformanceDataSeeder
{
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
                "Performance data is restricted to local celd_test.");
        }

        using var scope = services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<CELDDbContext>();

        var categoryId = Guid.Parse(
            "11111111-1111-1111-1111-111111111111");

        var student = await db.Users.SingleAsync(
            u => u.Username == "student1");

        for (var i = 1; i <= 50; i++)
        {
            var equipmentId = Guid.Parse(
                $"90000000-0000-0000-0000-{i:D12}");

            if (!await db.EquipmentItems.AnyAsync(
                e => e.Id == equipmentId))
            {
                db.EquipmentItems.Add(
                    new EquipmentItem(
                        equipmentId,
                        $"PERF-{i:D3}",
                        $"Performance Test Equipment {i:D3}",
                        categoryId,
                        "Synthetic equipment for performance testing."));
            }
        }

        await db.SaveChangesAsync();

        for (var i = 1; i <= 100; i++)
        {
            var reservationId = Guid.Parse(
                $"91000000-0000-0000-0000-{i:D12}");

            if (await db.Reservations.AnyAsync(
                r => r.Id == reservationId))
            {
                continue;
            }

            var equipmentNumber = ((i - 1) % 50) + 1;

            var equipmentId = Guid.Parse(
                $"90000000-0000-0000-0000-{equipmentNumber:D12}");

            var start = DateTime.UtcNow.Date.AddDays(-i);

            var reservation = new Reservation(
                reservationId,
                equipmentId,
                "999000001",
                start,
                start.AddHours(2));

            reservation.Cancel();

            db.Reservations.Add(reservation);

            db.ReservationEvents.Add(
                new ReservationEvent(
                    reservationId,
                    student.Id,
                    ReservationEventType.Created,
                    null,
                    ReservationStatus.Reserved,
                    reservation.CreatedAtUtc));

            db.ReservationEvents.Add(
                new ReservationEvent(
                    reservationId,
                    student.Id,
                    ReservationEventType.Cancelled,
                    ReservationStatus.Reserved,
                    ReservationStatus.Cancelled,
                    reservation.CreatedAtUtc!.Value.AddMilliseconds(1)));
        }

        await db.SaveChangesAsync();

        var equipmentCount =
            await db.EquipmentItems.CountAsync();

        var historicalCount =
            await db.Reservations.CountAsync(
                r => r.Status == ReservationStatus.Cancelled ||
                     r.Status == ReservationStatus.Returned);

        if (equipmentCount < 50 || historicalCount < 100)
        {
            throw new InvalidOperationException(
                "Minimum performance dataset was not reached.");
        }

        Console.WriteLine(
            $"Performance dataset: {equipmentCount} equipment items, " +
            $"{historicalCount} historical reservations.");
    }
}
