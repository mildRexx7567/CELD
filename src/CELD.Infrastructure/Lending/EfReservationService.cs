using CELD.Application.Lending;
using CELD.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CELD.Infrastructure.Lending;

public sealed class EfReservationService : IReservationService
{
    private readonly CELDDbContext _db;

    public EfReservationService(CELDDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ReservationListItem>> ListAsync(
        ReservationSearchFilter filter,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Reservations.AsQueryable();

        if (filter.EquipmentItemId.HasValue)
        {
            query = query.Where(
                x => x.EquipmentItemId ==
                filter.EquipmentItemId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.StudentNumber))
        {
            query = query.Where(
                x => x.StudentNumber == filter.StudentNumber);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(
                x => x.Status == filter.Status.Value);
        }

        return await query
            .OrderByDescending(x => x.CreatedAtUtc.HasValue)
            .ThenByDescending(x => x.CreatedAtUtc)
            .ThenBy(x => x.Id)
            .Select(x => new ReservationListItem(
                x.Id,
                x.EquipmentItemId,
                x.StudentNumber,
                x.ReservedFromUtc,
                x.ReservedUntilUtc, x.Status.ToString(), x.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<ReservationView> CreateAsync(
        CreateReservationCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.ActorUserId == Guid.Empty)
        {
            throw new ArgumentException("Actor user ID is required.");
        }

        if (command.ReservedFromUtc >= command.ReservedUntilUtc)
        {
            throw new ArgumentException(
                "Reservation end must be after reservation start.");
        }

        var equipmentExists = await _db.EquipmentItems.AnyAsync(
            x => x.Id == command.EquipmentItemId,
            cancellationToken);

        if (!equipmentExists)
        {
            throw new KeyNotFoundException(
                "Equipment not found.");
        }

        var studentExists = await _db.Students.AnyAsync(
            x => x.StudentNumber == command.StudentNumber,
            cancellationToken);

        if (!studentExists)
        {
            throw new KeyNotFoundException(
                "Student not found.");
        }

        var conflict = await _db.Reservations.AnyAsync(
            x => x.EquipmentItemId == command.EquipmentItemId &&
                 (x.Status == ReservationStatus.Reserved ||
                  x.Status == ReservationStatus.CheckedOut),
            cancellationToken);

        var openLoan = await _db.LendingTransactions.AnyAsync(
            x => x.EquipmentItemId == command.EquipmentItemId &&
                 x.ReturnedUtc == null,
            cancellationToken);

        if (conflict || openLoan)
        {
            throw new ReservationConflictException(
                "Equipment is currently unavailable.");
        }

        var reservation = new Reservation(
            Guid.NewGuid(),
            command.EquipmentItemId,
            command.StudentNumber,
            command.ReservedFromUtc,
            command.ReservedUntilUtc);

        _db.Reservations.Add(reservation);

        var auditEvent = new ReservationEvent(
            reservation.Id,
            command.ActorUserId,
            ReservationEventType.Created,
            null,
            ReservationStatus.Reserved,
            reservation.CreatedAtUtc);

        _db.ReservationEvents.Add(auditEvent);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException pg &&
            ((pg.SqlState == "23P01" &&
              pg.ConstraintName == "EX_Reservations_NoOverlap") ||
             (pg.SqlState == "23505" &&
              pg.ConstraintName == "UX_Reservations_OneActivePerEquipment")))
        {
            _db.Entry(auditEvent).State = EntityState.Detached;
            _db.Entry(reservation).State = EntityState.Detached;

            throw new ReservationConflictException(
                "Equipment is currently unavailable.",
                ex);
        }

        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException pg &&
            pg.SqlState == "23503" &&
            (pg.ConstraintName == "FK_Reservations_EquipmentItems_EquipmentItemId" ||
             pg.ConstraintName == "FK_Reservations_Students_StudentNumber"))
        {
            _db.Entry(auditEvent).State = EntityState.Detached;
            _db.Entry(reservation).State = EntityState.Detached;

            throw new KeyNotFoundException(
                "Equipment or student no longer exists.",
                ex);
        }

        return new ReservationView(
            reservation.Id,
            reservation.EquipmentItemId,
            reservation.StudentNumber,
            reservation.ReservedFromUtc,
            reservation.ReservedUntilUtc, reservation.Status.ToString(), reservation.CreatedAtUtc);
    }

    public async Task<bool> CancelAsync(
        CancelReservationCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.ActorUserId == Guid.Empty)
        {
            throw new ArgumentException("Actor user ID is required.");
        }

        var reservation = await _db.Reservations
            .FirstOrDefaultAsync(
                x => x.Id == command.ReservationId,
                cancellationToken);

        if (reservation is null)
        {
            return false;
        }

        var previousStatus = reservation.Status;

        reservation.Cancel();

        var auditEvent = new ReservationEvent(
            reservation.Id,
            command.ActorUserId,
            ReservationEventType.Cancelled,
            previousStatus,
            reservation.Status);

        _db.ReservationEvents.Add(auditEvent);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ReservationConflictException(
                "The reservation was modified by another operation.",
                ex);
        }

        return true;
    }

    public async Task<ReservationDetail?> GetAsync(
        Guid reservationId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Reservations
            .Where(x => x.Id == reservationId)
            .Select(x => new ReservationDetail(
                x.Id,
                x.EquipmentItemId,
                x.StudentNumber,
                x.ReservedFromUtc,
                x.ReservedUntilUtc, x.Status.ToString(), x.CreatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StudentReservationHistoryItem>>
        ListForStudentAsync(
            string studentNumber,
            CancellationToken cancellationToken = default)
    {
        return await _db.Reservations
            .Where(x => x.StudentNumber == studentNumber)
            .OrderByDescending(x => x.CreatedAtUtc.HasValue)
            .ThenByDescending(x => x.CreatedAtUtc)
            .ThenBy(x => x.Id)
            .Select(x => new StudentReservationHistoryItem(
                x.Id,
                x.EquipmentItemId,
                x.ReservedFromUtc,
                x.ReservedUntilUtc, x.Status.ToString(), x.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ReservationEventView>>
        ListEventsAsync(
            Guid reservationId,
            CancellationToken cancellationToken = default)
    {
        return await (
            from e in _db.ReservationEvents.AsNoTracking()
            join u in _db.Users.AsNoTracking()
                on e.ActorUserId equals u.Id
            where e.ReservationId == reservationId
            orderby e.OccurredAtUtc, e.Id
            select new ReservationEventView(
                e.Id,
                e.ReservationId,
                e.ActorUserId,
                u.Username,
                e.EventType.ToString(),
                e.OccurredAtUtc,
                e.PreviousStatus.HasValue
                    ? e.PreviousStatus.Value.ToString()
                    : null,
                e.NewStatus.ToString()))
            .ToListAsync(cancellationToken);
    }
}
