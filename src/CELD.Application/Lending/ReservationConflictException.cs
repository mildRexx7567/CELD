namespace CELD.Application.Lending;

public sealed class ReservationConflictException : InvalidOperationException
{
    public ReservationConflictException(string message)
        : base(message)
    {
    }

    public ReservationConflictException(
        string message,
        Exception innerException)
        : base(message, innerException)
    {
    }
}
