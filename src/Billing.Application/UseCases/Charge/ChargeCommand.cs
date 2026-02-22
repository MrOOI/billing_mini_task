namespace Billing.Application.UseCases.Charge;

public record ChargeCommand(
    string AccountId,
    decimal Amount,
    string Currency,
    string ExternalTransactionId);
