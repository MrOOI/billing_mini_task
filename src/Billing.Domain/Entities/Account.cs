using Billing.Domain.Exceptions;

namespace Billing.Domain.Entities;

public class Account
{
    public string Id { get; private set; } = default!;
    public decimal Balance { get; private set; }

    // EF Core uchun parametrsiz constructor
    private Account() { }

    public Account(string id, decimal initialBalance)
    {
        Id      = id;
        Balance = initialBalance;
    }

    /// <summary>
    /// Balansdan miqdorni ayiradi. Mablag' yetarli bo'lmasa exception otadi.
    /// </summary>
    public void Debit(decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Debit amount must be positive.", nameof(amount));

        if (Balance < amount)
            throw new InsufficientFundsException(Balance, amount);

        Balance -= amount;
    }

    /// <summary>
    /// Refund natijasida balansni oshiradi.
    /// </summary>
    public void Credit(decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Credit amount must be positive.", nameof(amount));

        Balance += amount;
    }
}
