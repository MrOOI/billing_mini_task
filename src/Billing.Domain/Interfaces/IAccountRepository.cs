using Billing.Domain.Entities;

namespace Billing.Domain.Interfaces;

public interface IAccountRepository
{
    /// <summary>
    /// Write lock siz account ni oladi (faqat idempotency natijasi uchun ishlatiladi).
    /// </summary>
    Task<Account?> GetByIdAsync(string accountId, CancellationToken ct = default);

    /// <summary>
    /// PostgreSQL satr darajasidagi write lock bilan account ni oladi (SELECT … FOR UPDATE).
    /// Ochiq transaction ichida chaqirilishi shart.
    /// </summary>
    Task<Account?> GetByIdForUpdateAsync(string accountId, CancellationToken ct = default);
}
