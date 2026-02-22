namespace Billing.Domain.Interfaces;

public interface IUnitOfWork
{
    /// <summary>
    /// <paramref name="operation"/> ni berilgan isolation level bilan database
    /// transaction ichida bajaradi. EF Core execution strategy butun blokni o'rab
    /// oladi, shuning uchun vaqtinchalik nosozliklar (deadlock larni ham o'z ichiga
    /// olgan) avtomatik ravishda qayta uriniladi.
    /// SaveChanges blok ichida chaqiriladi — yaratilgan IDlar bu metod
    /// qaytishidan oldin mavjud bo'ladi.
    /// </summary>
    Task ExecuteInTransactionAsync(
        Func<Task> operation,
        System.Data.IsolationLevel isolationLevel = System.Data.IsolationLevel.RepeatableRead,
        CancellationToken ct = default);
}
