using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Billing.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Billing.Infrastructure.Persistence.Repositories;

public class LedgerEntryRepository : ILedgerEntryRepository
{
    private readonly AppDbContext _context;

    public LedgerEntryRepository(AppDbContext context) => _context = context;

    public Task<LedgerEntry?> GetByExternalTransactionIdAsync(
        string externalTransactionId,
        CancellationToken ct = default) =>
        _context.LedgerEntries
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.ExternalTransactionId == externalTransactionId, ct);

    /// <summary>
    /// Berilgan asl charge uchun barcha muvaffaqiyatli refund larning
    /// umumiy musbat miqdorini qaytaradi.
    /// Joriy transaction SERIALIZABLE isolation da bajarilganligi sababli,
    /// PostgreSQL SSI parallel refund larni aniqlaydi va birini qayta urinishga majburlaydi.
    /// </summary>
    public Task<decimal> GetTotalRefundedAmountAsync(
        string originalTransactionId,
        CancellationToken ct = default) =>
        _context.LedgerEntries
            .Where(e => e.OriginalTransactionId == originalTransactionId
                     && e.Type == LedgerEntryType.Refund)
            .SumAsync(e => e.Amount, ct);

    public async Task AddAsync(LedgerEntry entry, CancellationToken ct = default) =>
        await _context.LedgerEntries.AddAsync(entry, ct);
}
