namespace CELD.Application.Lending;

public sealed record ReservationEventView(
    Guid Id,
    Guid ReservationId,
    Guid ActorUserId,
    string ActorUsername,
    string EventType,
    DateTime OccurredAtUtc,
    string? PreviousStatus,
    string NewStatus);
