namespace CELD.Application.Lending;

public sealed class LendingTransaction
{
    private LendingTransaction()
    {
    }

    public LendingTransaction(
        Guid id,
        Guid equipmentItemId,
        string studentNumber,
        DateTime checkedOutUtc,
        Guid? reservationId = null)
    {
        Id = id;
        EquipmentItemId = equipmentItemId;
        StudentNumber = studentNumber;
        CheckedOutUtc = checkedOutUtc;
        ReservationId = reservationId;
    }

    public Guid Id { get; private set; }

    public Guid? ReservationId { get; private set; }

    public Guid EquipmentItemId { get; private set; }

    public string StudentNumber { get; private set; } = string.Empty;

    public DateTime CheckedOutUtc { get; private set; }

    public DateTime? ReturnedUtc { get; private set; }

    public void ReturnItem(DateTime returnedUtc)
    {
        if (ReturnedUtc.HasValue)
        {
            throw new ReservationConflictException(
                "Equipment has already been returned.");
        }

        if (returnedUtc < CheckedOutUtc)
        {
            throw new ArgumentException(
                "Return date cannot be before checkout date.");
        }

        ReturnedUtc = returnedUtc;
    }
}
