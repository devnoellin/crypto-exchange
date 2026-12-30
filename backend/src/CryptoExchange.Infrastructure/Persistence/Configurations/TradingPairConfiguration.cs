using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CryptoExchange.Domain.Markets;

namespace CryptoExchange.Infrastructure.Persistence.Configurations;

public sealed class TradingPairConfiguration : IEntityTypeConfiguration<TradingPair>
{
    public void Configure(EntityTypeBuilder<TradingPair> builder)
    {
        builder.ToTable("trading_pairs");
        builder.HasKey(pair => pair.Symbol);
        builder.Property(pair => pair.Symbol).HasColumnName("symbol").HasMaxLength(24);
        builder.Property(pair => pair.BaseAsset).HasColumnName("base_asset").HasMaxLength(16).IsRequired();
        builder.Property(pair => pair.QuoteAsset).HasColumnName("quote_asset").HasMaxLength(16).IsRequired();
        builder.Property(pair => pair.InitialPrice).HasColumnName("initial_price").HasPrecision(28, 8);
        builder.Property(pair => pair.PricePrecision).HasColumnName("price_precision");
        builder.Property(pair => pair.QuantityPrecision).HasColumnName("quantity_precision");
        builder.Property(pair => pair.MinOrderQuantity).HasColumnName("min_order_quantity").HasPrecision(28, 8);
        builder.Property(pair => pair.IsActive).HasColumnName("is_active");
    }
}
