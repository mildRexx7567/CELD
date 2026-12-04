namespace CELD.Application.Lending;

public sealed record CheckoutEquipmentCommand(
    Guid EquipmentItemId,
    string StudentNumber,
    Guid? ReservationId = null);
