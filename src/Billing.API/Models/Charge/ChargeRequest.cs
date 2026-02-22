namespace Billing.API.Models.Charge;

public record ChargeRequest(
    string AccountId,
    decimal Amount,
    string Currency,
    string ExternalTransactionId);
