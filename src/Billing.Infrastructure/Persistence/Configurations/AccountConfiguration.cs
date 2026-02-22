using Billing.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Billing.Infrastructure.Persistence.Configurations;

public class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("Accounts");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .HasColumnType("varchar(50)")
            .ValueGeneratedNever();

        builder.Property(a => a.Balance)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        // PostgreSQL xmin system column optimistic concurrency token sifatida ishlatiladi.
        // Boshqa transaction bizning read va write orasida satrni o'zgartirsa,
        // EF Core DbUpdateConcurrencyException otadi — qo'shimcha column kerak emas.
        builder.Property<uint>("xmin")
            .HasColumnType("xid")
            .IsRowVersion();
    }
}
