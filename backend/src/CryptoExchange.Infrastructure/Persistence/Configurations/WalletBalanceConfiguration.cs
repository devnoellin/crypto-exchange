using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CryptoExchange.Domain.Wallets;

namespace CryptoExchange.Infrastructure.Persistence.Configurations;

public sealed class WalletBalanceConfiguration : IEntityTypeConfiguration<WalletBalance>
{
    public void Configure(EntityTypeBuilder<WalletBalance> builder)
    {
        builder.ToTable("wallet_balances");
        builder.HasKey(wallet => wallet.Id);
        builder.Property(wallet => wallet.Id).HasColumnName("id");
        builder.Property(wallet => wallet.AccountId).HasColumnName("account_id");
        builder.Property(wallet => wallet.Asset).HasColumnName("asset").HasMaxLength(20).IsRequired();
        builder.Property(wallet => wallet.Available).HasColumnName("available").HasPrecision(28, 8);
        builder.Property(wallet => wallet.Locked).HasColumnName("locked").HasPrecision(28, 8);
        builder.Property(wallet => wallet.Version).HasColumnName("version").IsConcurrencyToken();
        builder.Property(wallet => wallet.UpdatedAt).HasColumnName("updated_at");
        builder.HasIndex(wallet => new { wallet.AccountId, wallet.Asset }).IsUnique();
        builder.Ignore(wallet => wallet.DomainEvents);
        builder.Ignore(wallet => wallet.Total);
    }
}
