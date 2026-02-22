namespace Billing.API.Models.Charge;

public record ChargeResponse(
    int LedgerEntryId,
    string AccountId,
    decimal NewBalance,
    string Currency,
    string ExternalTransactionId,
    DateTime CreatedAt,
    bool Idempotent);
