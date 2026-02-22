using Billing.Domain.Enums;

namespace Billing.Domain.Entities;

public class LedgerEntry
{
    public int Id { get; private set; }
    public string AccountId { get; private set; } = default!;

    /// <summary>
    /// Yozuv turi: Charge (manfiy miqdor) yoki Refund (musbat miqdor).
    /// </summary>
    public LedgerEntryType Type { get; private set; }

    /// <summary>
    /// Charge uchun manfiy qiymat (masalan, -150.75), Refund uchun musbat (masalan, +50.00).
    /// </summary>
    public decimal Amount { get; private set; }

    public string Currency { get; private set; } = default!;
    public string ExternalTransactionId { get; private set; } = default!;

    /// <summary>
    /// Faqat Refund uchun — bog'liq bo'lgan asl charge ning ExternalTransactionId si.
    /// Charge yozuvlarida null bo'ladi.
    /// </summary>
    public string? OriginalTransactionId { get; private set; }

    /// <summary>
    /// Ushbu yozuv qo'llanilgandan keyin account balansining snapshot'i.
    /// Idempotent takrorlashlarda aynan bir xil balansni qaytarish uchun saqlanadi.
    /// </summary>
    public decimal BalanceAfter { get; private set; }

    public DateTime CreatedAt { get; private set; }

    // EF Core uchun parametrsiz constructor
    private LedgerEntry() { }

    /// <summary>
    /// Charge uchun ledger entry yaratadi. Amount avtomatik manfiy saqlanadi.
    /// </summary>
    public static LedgerEntry ForCharge(
        string accountId,
        decimal chargeAmount,
        string currency,
        string externalTransactionId,
        decimal balanceAfter) => new()
    {
        AccountId             = accountId,
        Type                  = LedgerEntryType.Charge,
        Amount                = -chargeAmount,   // manfiy = debet
        Currency              = currency,
        ExternalTransactionId = externalTransactionId,
        OriginalTransactionId = null,
        BalanceAfter          = balanceAfter,
        CreatedAt             = DateTime.UtcNow
    };

    /// <summary>
    /// Refund uchun ledger entry yaratadi. Amount musbat saqlanadi.
    /// </summary>
    public static LedgerEntry ForRefund(
        string accountId,
        decimal refundAmount,
        string currency,
        string externalTransactionId,
        string originalTransactionId,
        decimal balanceAfter) => new()
    {
        AccountId             = accountId,
        Type                  = LedgerEntryType.Refund,
        Amount                = refundAmount,    // musbat = kredit
        Currency              = currency,
        ExternalTransactionId = externalTransactionId,
        OriginalTransactionId = originalTransactionId,
        BalanceAfter          = balanceAfter,
        CreatedAt             = DateTime.UtcNow
    };
}
