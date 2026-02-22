namespace Billing.API.Models.Refund;

public record RefundResponse(
    int LedgerEntryId,
    string AccountId,
    decimal RefundedAmount,
    decimal NewBalance,
    string Currency,
    string OriginalTransactionId,
    string ExternalTransactionId,
    DateTime CreatedAt,
    bool Idempotent);
