using CELD.Application.Lending;
using CELD.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CELD.Infrastructure.Lending;

public sealed class EfLendingService : ILendingService
{
    private readonly CELDDbContext _db;

    public EfLendingService(CELDDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<LendingTransactionView>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        return await _db.LendingTransactions
            .Select(x => new LendingTransactionView(
                x.Id,
                x.EquipmentItemId,
                x.StudentNumber,
                x.CheckedOutUtc,
                x.ReturnedUtc, x.ReservationId))
            .ToListAsync(cancellationToken);
    }

    public async Task<LendingTransactionView> CheckoutAsync(
        CheckoutEquipmentCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.ActorUserId == Guid.Empty)
        {
            throw new ArgumentException("Actor user ID is required.");
        }

        if (!command.ReservationId.HasValue ||
            command.ReservationId.Value == Guid.Empty)
        {
            throw new ArgumentException(
                "A reservation is required for checkout.");
        }

        var reservation = await _db.Reservations
            .FirstOrDefaultAsync(
                x => x.Id == command.ReservationId.Value,
                cancellationToken);

        if (reservation is null)
        {
            throw new KeyNotFoundException(
                "Reservation not found.");
        }

        if (reservation.Status != ReservationStatus.Reserved)
        {
            throw new ReservationConflictException(
                "Reservation is not available for checkout.");
        }

        if (reservation.EquipmentItemId != command.EquipmentItemId ||
            reservation.StudentNumber != command.StudentNumber)
        {
            throw new ReservationConflictException(
                "Equipment or student does not match the reservation.");
        }

        var activeLoans = await _db.LendingTransactions
            .CountAsync(
                x => x.StudentNumber == command.StudentNumber &&
                     x.ReturnedUtc == null,
                cancellationToken);

        if (activeLoans >= 2)
        {
            throw new ReservationConflictException(
                "Students cannot have more than 2 active equipment loans.");
        }

        var openTransaction = await _db.LendingTransactions
            .AnyAsync(
                x => x.EquipmentItemId == command.EquipmentItemId &&
                     x.ReturnedUtc == null,
                cancellationToken);

        if (openTransaction)
        {
            throw new ReservationConflictException(
                "Equipment is already checked out.");
        }

        var previousStatus = reservation.Status;

        reservation.Checkout();

        var auditEvent = new ReservationEvent(
            reservation.Id,
            command.ActorUserId,
            ReservationEventType.CheckedOut,
            previousStatus,
            reservation.Status);

        _db.ReservationEvents.Add(auditEvent);

        var transaction = new LendingTransaction(
            Guid.NewGuid(),
            reservation.EquipmentItemId,
            reservation.StudentNumber,
            DateTime.UtcNow,
            reservation.Id);

        _db.LendingTransactions.Add(transaction);

        await SaveChangesAsync(cancellationToken);

        return new LendingTransactionView(
            transaction.Id,
            transaction.EquipmentItemId,
            transaction.StudentNumber,
            transaction.CheckedOutUtc,
            transaction.ReturnedUtc, transaction.ReservationId);
    }

    public async Task<LendingTransactionView?> ReturnAsync(
        ReturnEquipmentCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.ActorUserId == Guid.Empty)
        {
            throw new ArgumentException("Actor user ID is required.");
        }

        var transaction = await _db.LendingTransactions
            .FirstOrDefaultAsync(
                x => x.Id == command.LendingTransactionId,
                cancellationToken);

        if (transaction is null)
        {
            return null;
        }

        if (transaction.ReturnedUtc.HasValue)
        {
            throw new ReservationConflictException(
                "Equipment has already been returned.");
        }

        if (transaction.ReservationId.HasValue)
        {
            var reservation = await _db.Reservations
                .FirstOrDefaultAsync(
                    x => x.Id == transaction.ReservationId.Value,
                    cancellationToken);

            if (reservation is null)
            {
                throw new ReservationConflictException(
                    "Associated reservation not found.");
            }

            var previousStatus = reservation.Status;

            reservation.Return();

            var auditEvent = new ReservationEvent(
                reservation.Id,
                command.ActorUserId,
                ReservationEventType.Returned,
                previousStatus,
                reservation.Status);

            _db.ReservationEvents.Add(auditEvent);
        }

        transaction.ReturnItem(DateTime.UtcNow);

        await SaveChangesAsync(cancellationToken);

        return new LendingTransactionView(
            transaction.Id,
            transaction.EquipmentItemId,
            transaction.StudentNumber,
            transaction.CheckedOutUtc,
            transaction.ReturnedUtc, transaction.ReservationId);
    }

    private async Task SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ReservationConflictException(
                "The record was modified by another operation.",
                ex);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException pg &&
                  pg.SqlState == "23505" &&
                  (pg.ConstraintName == "IX_LendingTransactions_EquipmentItemId" ||
                   pg.ConstraintName == "IX_LendingTransactions_ReservationId"))
        {
            throw new ReservationConflictException(
                "A conflicting checkout already exists.",
                ex);
        }
    }
}


