using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CryptoExchange.Domain.Automation;

namespace CryptoExchange.Infrastructure.Persistence.Configurations;

public sealed class GridBotConfiguration : IEntityTypeConfiguration<GridBot>
{
    public void Configure(EntityTypeBuilder<GridBot> builder)
    {
        builder.ToTable("grid_bots");
        builder.HasKey(bot => bot.Id);
        builder.Property(bot => bot.Id).HasColumnName("id");
        builder.Property(bot => bot.AccountId).HasColumnName("account_id");
        builder.Property(bot => bot.Symbol).HasColumnName("symbol").HasMaxLength(24).IsRequired();
        builder.Property(bot => bot.LowerPrice).HasColumnName("lower_price").HasPrecision(28, 8);
        builder.Property(bot => bot.UpperPrice).HasColumnName("upper_price").HasPrecision(28, 8);
        builder.Property(bot => bot.GridCount).HasColumnName("grid_count");
        builder.Property(bot => bot.InvestmentUsdt).HasColumnName("investment_usdt").HasPrecision(28, 8);
        builder.Property(bot => bot.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(16);
        builder.Property(bot => bot.LastGridIndex).HasColumnName("last_grid_index");
        builder.Property(bot => bot.CompletedArbitrages).HasColumnName("completed_arbitrages");
        builder.Property(bot => bot.RealizedProfitUsdt).HasColumnName("realized_profit_usdt").HasPrecision(28, 8);
        builder.Property(bot => bot.Version).HasColumnName("version").IsConcurrencyToken();
        builder.Property(bot => bot.CreatedAt).HasColumnName("created_at");
        builder.Property(bot => bot.StoppedAt).HasColumnName("stopped_at");
        builder.HasIndex(bot => new { bot.AccountId, bot.Status });
        builder.HasIndex(bot => new { bot.Symbol, bot.Status });
        builder.Ignore(bot => bot.DomainEvents);
        builder.Ignore(bot => bot.GridStep);
    }
}
