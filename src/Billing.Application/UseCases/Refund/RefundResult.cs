namespace Billing.Application.UseCases.Refund;

public record RefundResult(
    int LedgerEntryId,
    string AccountId,
    decimal RefundedAmount,
    decimal NewBalance,
    string Currency,
    string OriginalTransactionId,
    string ExternalTransactionId,
    DateTime CreatedAt,
    bool Idempotent);
