namespace CELD.Application.Lending;

public sealed class Reservation
{
    private Reservation()
    {
    }

    public Reservation(
        Guid id,
        Guid equipmentItemId,
        string studentNumber,
        DateTime reservedFromUtc,
        DateTime reservedUntilUtc)
    {
        if (reservedFromUtc >= reservedUntilUtc)
        {
            throw new ArgumentException(
                "Reservation end must be after reservation start.");
        }

        Id = id;
        EquipmentItemId = equipmentItemId;
        StudentNumber = studentNumber;
        CreatedAtUtc = DateTime.UtcNow;
        ReservedFromUtc = reservedFromUtc;
        ReservedUntilUtc = reservedUntilUtc;
        Status = ReservationStatus.Reserved;
    }

    public Guid Id { get; private set; }

    public Guid EquipmentItemId { get; private set; }

    public string StudentNumber { get; private set; } = string.Empty;

    public DateTime? CreatedAtUtc { get; private set; }

    public DateTime ReservedFromUtc { get; private set; }

    public DateTime ReservedUntilUtc { get; private set; }

    public ReservationStatus Status { get; private set; }
        = ReservationStatus.Reserved;

    public void Checkout()
    {
        if (Status != ReservationStatus.Reserved)
        {
            throw new ReservationConflictException(
                "Only reserved equipment can be checked out.");
        }

        Status = ReservationStatus.CheckedOut;
    }

    public void Return()
    {
        if (Status != ReservationStatus.CheckedOut)
        {
            throw new ReservationConflictException(
                "Only checked out equipment can be returned.");
        }

        Status = ReservationStatus.Returned;
    }

    public void Cancel()
    {
        if (Status != ReservationStatus.Reserved)
        {
            throw new ReservationConflictException(
                "Only active reservations can be cancelled.");
        }

        Status = ReservationStatus.Cancelled;
    }
}
