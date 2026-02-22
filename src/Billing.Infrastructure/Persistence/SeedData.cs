using Billing.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Billing.Infrastructure.Persistence;

public static class SeedData
{
    public static async Task SeedAsync(AppDbContext context)
    {
        if (await context.Accounts.AnyAsync())
            return;

        context.Accounts.AddRange(
            new Account("A123", 500.00m),
            new Account("A456", 1000.00m));

        await context.SaveChangesAsync();
    }
}
