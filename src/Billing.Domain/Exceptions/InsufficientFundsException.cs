namespace Billing.Domain.Exceptions;

public sealed class InsufficientFundsException : Exception
{
    public decimal CurrentBalance { get; }
    public decimal RequestedAmount { get; }

    public InsufficientFundsException(decimal currentBalance, decimal requestedAmount)
        : base($"Insufficient funds. Current balance: {currentBalance}, requested: {requestedAmount}.")
    {
        CurrentBalance = currentBalance;
        RequestedAmount = requestedAmount;
    }
}
