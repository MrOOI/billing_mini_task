namespace Billing.Application.UseCases.Refund;

/// <param name="OriginalTransactionId">Qaytarilishi kerak bo'lgan asl charge ning ExternalTransactionId si.</param>
/// <param name="Amount">Qaytariladigan miqdor — to'liq yoki qisman bo'lishi mumkin.</param>
/// <param name="Currency">Asl charge currency bilan mos kelishi shart.</param>
/// <param name="ExternalTransactionId">Ushbu refund uchun idempotency kaliti.</param>
public record RefundCommand(
    string OriginalTransactionId,
    decimal Amount,
    string Currency,
    string ExternalTransactionId);
