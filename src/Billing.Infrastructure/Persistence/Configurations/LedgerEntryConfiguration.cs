using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Billing.Infrastructure.Persistence.Configurations;

public class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntry>
{
    public void Configure(EntityTypeBuilder<LedgerEntry> builder)
    {
        builder.ToTable("LedgerEntries");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedOnAdd();

        builder.Property(e => e.AccountId)
            .HasColumnType("varchar(50)")
            .IsRequired();

        // Enum int sifatida saqlanadi: 1 = Charge, 2 = Refund
        builder.Property(e => e.Type)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(e => e.Amount)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(e => e.Currency)
            .HasColumnType("varchar(10)")
            .IsRequired();

        builder.Property(e => e.ExternalTransactionId)
            .HasColumnType("varchar(100)")
            .IsRequired();

        // Faqat Refund yozuvlarida to'ldiriladi; Charge yozuvlarida NULL.
        builder.Property(e => e.OriginalTransactionId)
            .HasColumnType("varchar(100)")
            .IsRequired(false);

        builder.Property(e => e.BalanceAfter)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(e => e.CreatedAt)
            .IsRequired();

        // UNIQUE index — Database darajasidagi idempotency himoyasi.
        // Agar bir xil ExternalTransactionId bilan ikkita parallel request
        // ikkalasi ham application darajasidagi tekshiruvdan o'tsa,
        // bu yerda faqat bitta INSERT muvaffaqiyatli bo'ladi.
        builder.HasIndex(e => e.ExternalTransactionId)
            .IsUnique()
            .HasDatabaseName("IX_LedgerEntries_ExternalTransactionId");

        // Berilgan asl charge uchun barcha refund larning umumiy miqdorini
        // hisoblash so'rovini tezlashtirish uchun index.
        builder.HasIndex(e => e.OriginalTransactionId)
            .HasDatabaseName("IX_LedgerEntries_OriginalTransactionId");

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(e => e.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
