namespace Billing.Domain.Exceptions;

public sealed class AccountNotFoundException : Exception
{
    public string AccountId { get; }

    public AccountNotFoundException(string accountId)
        : base($"Account '{accountId}' was not found.")
    {
        AccountId = accountId;
    }
}
