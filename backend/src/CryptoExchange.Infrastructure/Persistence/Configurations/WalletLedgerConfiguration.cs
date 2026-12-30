using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CryptoExchange.Domain.Wallets;

namespace CryptoExchange.Infrastructure.Persistence.Configurations;

public sealed class WalletLedgerConfiguration : IEntityTypeConfiguration<WalletLedger>
{
    public void Configure(EntityTypeBuilder<WalletLedger> builder)
    {
        builder.ToTable("wallet_ledgers");
        builder.HasKey(ledger => ledger.Id);
        builder.Property(ledger => ledger.Id).HasColumnName("id");
        builder.Property(ledger => ledger.AccountId).HasColumnName("account_id");
        builder.Property(ledger => ledger.Asset).HasColumnName("asset").HasMaxLength(20).IsRequired();
        builder.Property(ledger => ledger.TransactionType).HasColumnName("transaction_type").HasConversion<string>().HasMaxLength(32);
        builder.Property(ledger => ledger.Amount).HasColumnName("amount").HasPrecision(28, 8);
        builder.Property(ledger => ledger.AvailableAfter).HasColumnName("available_after").HasPrecision(28, 8);
        builder.Property(ledger => ledger.LockedAfter).HasColumnName("locked_after").HasPrecision(28, 8);
        builder.Property(ledger => ledger.ReferenceId).HasColumnName("reference_id").HasMaxLength(128);
        builder.Property(ledger => ledger.CreatedAt).HasColumnName("created_at");
        builder.HasIndex(ledger => new { ledger.AccountId, ledger.CreatedAt });
    }
}
