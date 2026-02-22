using Billing.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Billing.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    public UnitOfWork(AppDbContext context) => _context = context;

    /// <summary>
    /// <paramref name="operation"/> ni quyidagilarga o'raydi:
    ///   1. EF Core execution strategy — vaqtinchalik PostgreSQL xatolarida
    ///      (deadlock: 40P01, ulanish nosozliklari va boshqalar) butun blokni qayta urinadi.
    ///   2. So'ralgan isolation level da aniq database transaction.
    ///
    /// Change tracker har bir urinish boshida tozalanadi, shunda muvaffaqiyatsiz
    /// urinishda kuzatilgan entity lar qayta urinishga o'tmaydi.
    ///
    /// SaveChangesAsync operation tugagandan keyin blok ichida chaqiriladi,
    /// ya'ni avtomatik yaratilgan IDlar (masalan, LedgerEntry.Id) bu metod
    /// chaqiruvchiga qaytishidan oldin to'ldiriladi.
    /// </summary>
    public async Task ExecuteInTransactionAsync(
        Func<Task> operation,
        System.Data.IsolationLevel isolationLevel = System.Data.IsolationLevel.RepeatableRead,
        CancellationToken ct = default)
    {
        var strategy = _context.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            // Oldingi (muvaffaqiyatsiz) urinishdan qolgan holatni tozalash.
            _context.ChangeTracker.Clear();

            await using var tx = await _context.Database.BeginTransactionAsync(isolationLevel, ct);
            try
            {
                await operation();
                await _context.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            }
            catch
            {
                await tx.RollbackAsync(ct);
                throw;
            }
        });
    }
}
