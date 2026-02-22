using Billing.Domain.Interfaces;
using Billing.Infrastructure.Persistence;
using Billing.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Billing.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                // EF Core execution strategy: vaqtinchalik nosozliklarda qayta urinadi,
                // jumladan PostgreSQL deadlock lari (SqlState 40P01) va
                // SERIALIZABLE transaksiyalar uchun serializatsiya xatolari (40001),
                // ulanish darajasidagi vaqtinchalik xatolar (maksimal 3 urinish, 5 soniya kechikish).
                npgsql.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorCodesToAdd: ["40P01", "40001"])));  // deadlock + serialization failure

        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<ILedgerEntryRepository, LedgerEntryRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
