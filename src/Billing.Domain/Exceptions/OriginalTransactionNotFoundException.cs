namespace Billing.Domain.Exceptions;

public sealed class OriginalTransactionNotFoundException : Exception
{
    public string OriginalTransactionId { get; }

    public OriginalTransactionNotFoundException(string originalTransactionId)
        : base($"Asl transaction '{originalTransactionId}' topilmadi yoki u charge turi emas.")
    {
        OriginalTransactionId = originalTransactionId;
    }
}
