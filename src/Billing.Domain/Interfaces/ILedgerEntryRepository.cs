using Billing.Domain.Entities;

namespace Billing.Domain.Interfaces;

public interface ILedgerEntryRepository
{
    Task<LedgerEntry?> GetByExternalTransactionIdAsync(
        string externalTransactionId,
        CancellationToken ct = default);

    /// <summary>
    /// Berilgan asl charge uchun barcha refund larning umumiy miqdorini qaytaradi.
    /// Agar refund lar bo'lmasa 0 qaytaradi.
    /// </summary>
    Task<decimal> GetTotalRefundedAmountAsync(
        string originalTransactionId,
        CancellationToken ct = default);

    Task AddAsync(LedgerEntry entry, CancellationToken ct = default);
}
