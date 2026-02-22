namespace Billing.Domain.Exceptions;

public sealed class RefundExceedsOriginalAmountException : Exception
{
    /// <summary>Asl charge miqdori (musbat).</summary>
    public decimal OriginalAmount { get; }

    /// <summary>Avvalgi refund lar orqali qaytarilgan umumiy miqdor.</summary>
    public decimal AlreadyRefunded { get; }

    /// <summary>So'ralgan refund miqdori.</summary>
    public decimal RequestedRefund { get; }

    /// <summary>Hali qaytarilishi mumkin bo'lgan maksimal miqdor.</summary>
    public decimal MaxRefundable { get; }

    public RefundExceedsOriginalAmountException(
        decimal originalAmount,
        decimal alreadyRefunded,
        decimal requestedRefund)
        : base(
            $"Refund miqdori ({requestedRefund}) ruxsat etilgan maksimumdan ({originalAmount - alreadyRefunded}) oshib ketdi. " +
            $"Asl charge: {originalAmount}, allaqachon qaytarilgan: {alreadyRefunded}.")
    {
        OriginalAmount    = originalAmount;
        AlreadyRefunded   = alreadyRefunded;
        RequestedRefund   = requestedRefund;
        MaxRefundable     = originalAmount - alreadyRefunded;
    }
}
