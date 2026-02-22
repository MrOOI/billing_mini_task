namespace Billing.API.Models.Charge;

public record InsufficientFundsResponse(
    string Error,
    decimal CurrentBalance,
    decimal RequestedAmount);
