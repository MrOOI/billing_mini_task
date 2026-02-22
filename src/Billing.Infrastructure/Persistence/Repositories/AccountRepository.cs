using Billing.Domain.Entities;
using Billing.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Billing.Infrastructure.Persistence.Repositories;

public class AccountRepository : IAccountRepository
{
    private readonly AppDbContext _context;

    public AccountRepository(AppDbContext context) => _context = context;

    public Task<Account?> GetByIdAsync(string accountId, CancellationToken ct = default) =>
        _context.Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == accountId, ct);

    /// <summary>
    /// Atrofidagi transaction davomida satr qulflanishi uchun SELECT ... FOR UPDATE chiqaradi.
    /// Bir xil accountga parallel charge lar bu yerda navbatda turadi, double-spend ning oldini oladi.
    /// </summary>
    public Task<Account?> GetByIdForUpdateAsync(string accountId, CancellationToken ct = default) =>
        _context.Accounts
            .FromSqlInterpolated(
                // xmin aniq ko'rsatilishi shart — SELECT * PostgreSQL system column larini
                // o'z ichiga olmaydi, shuning uchun EF Core ning o'rovchi subquery si
                // (b."xmin") "column does not exist" xatosi bilan muvaffaqiyatsiz bo'lardi.
                $"""SELECT "Id", "Balance", xmin FROM "Accounts" WHERE "Id" = {accountId} FOR UPDATE""")
            .FirstOrDefaultAsync(ct);
}
