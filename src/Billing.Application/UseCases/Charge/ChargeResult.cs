namespace Billing.Application.UseCases.Charge;

public record ChargeResult(
    int LedgerEntryId,
    string AccountId,
    decimal NewBalance,
    string Currency,
    string ExternalTransactionId,
    DateTime CreatedAt,
    bool Idempotent);
