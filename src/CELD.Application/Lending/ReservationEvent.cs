namespace CELD.Application.Lending;

public sealed class ReservationEvent
{
    public Guid Id { get; private set; }

    public Guid ReservationId { get; private set; }

    public Guid ActorUserId { get; private set; }

    public ReservationEventType EventType { get; private set; }

    public DateTime OccurredAtUtc { get; private set; }

    public ReservationStatus? PreviousStatus { get; private set; }

    public ReservationStatus NewStatus { get; private set; }

    private ReservationEvent()
    {
    }

    public ReservationEvent(
        Guid reservationId,
        Guid actorUserId,
        ReservationEventType eventType,
        ReservationStatus? previousStatus,
        ReservationStatus newStatus,
        DateTime? occurredAtUtc = null)
    {
        if (reservationId == Guid.Empty)
            throw new ArgumentException("Reservation ID is required.");

        if (actorUserId == Guid.Empty)
            throw new ArgumentException("Actor user ID is required.");

        Id = Guid.NewGuid();
        ReservationId = reservationId;
        ActorUserId = actorUserId;
        EventType = eventType;
        PreviousStatus = previousStatus;
        NewStatus = newStatus;
        OccurredAtUtc = occurredAtUtc ?? DateTime.UtcNow;
    }
}
