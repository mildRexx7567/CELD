using CELD.Application.Lending;
using CELD.Infrastructure.Lending;
using CELD.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CELD.Api.Tests;

public sealed class ReservationAuditTests : IClassFixture<CeldApiFactory>
{
    private readonly CeldApiFactory _factory;

    public ReservationAuditTests(CeldApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreateReservation_WhenAuditFails_RollsBackReservation()
    {
        using var client = TestHttpClient.Create(_factory);
        var connectionString =
            TestDatabase.GetConnectionString();

        Assert.False(string.IsNullOrWhiteSpace(connectionString));

        

        

        var options = new DbContextOptionsBuilder<CELDDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        var equipmentId = Guid.Parse(
            "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbd");

        var studentNumber = "999000002";
        var invalidActorId = Guid.NewGuid();

        var start = DateTime.UtcNow.Date.AddDays(90);
        var end = start.AddHours(2);

        await using var db = new CELDDbContext(options);

        Assert.False(await db.Users.AnyAsync(
            x => x.Id == invalidActorId));

        var before = await db.Reservations.CountAsync(
            x => x.EquipmentItemId == equipmentId &&
                 x.StudentNumber == studentNumber &&
                 x.ReservedFromUtc == start &&
                 x.ReservedUntilUtc == end);

        Assert.Equal(0, before);

        var service = new EfReservationService(db);

        var command = new CreateReservationCommand(
            equipmentId,
            studentNumber,
            start,
            end,
            invalidActorId);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => service.CreateAsync(command));

        var postgresException =
            Assert.IsType<PostgresException>(
                exception.InnerException);

        Assert.Equal("23503", postgresException.SqlState);

        Assert.Equal(
            "FK_ReservationEvents_Users_ActorUserId",
            postgresException.ConstraintName);

        await using var verificationDb =
            new CELDDbContext(options);

        var after = await verificationDb.Reservations.CountAsync(
            x => x.EquipmentItemId == equipmentId &&
                 x.StudentNumber == studentNumber &&
                 x.ReservedFromUtc == start &&
                 x.ReservedUntilUtc == end);

        Assert.Equal(before, after);

        Assert.False(
            await verificationDb.ReservationEvents.AnyAsync(
                x => x.ActorUserId == invalidActorId));
    }
}


