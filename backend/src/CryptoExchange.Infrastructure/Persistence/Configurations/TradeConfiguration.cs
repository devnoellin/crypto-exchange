using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CryptoExchange.Domain.Orders;

namespace CryptoExchange.Infrastructure.Persistence.Configurations;

public sealed class TradeConfiguration : IEntityTypeConfiguration<Trade>
{
    public void Configure(EntityTypeBuilder<Trade> builder)
    {
        builder.ToTable("trades");
        builder.HasKey(trade => trade.Id);
        builder.Property(trade => trade.Id).HasColumnName("id");
        builder.Property(trade => trade.Symbol).HasColumnName("symbol").HasMaxLength(24).IsRequired();
        builder.Property(trade => trade.BuyOrderId).HasColumnName("buy_order_id");
        builder.Property(trade => trade.SellOrderId).HasColumnName("sell_order_id");
        builder.Property(trade => trade.BuyerAccountId).HasColumnName("buyer_account_id");
        builder.Property(trade => trade.SellerAccountId).HasColumnName("seller_account_id");
        builder.Property(trade => trade.Price).HasColumnName("price").HasPrecision(28, 8);
        builder.Property(trade => trade.Quantity).HasColumnName("quantity").HasPrecision(28, 8);
        builder.Property(trade => trade.BuyerFee).HasColumnName("buyer_fee").HasPrecision(28, 8);
        builder.Property(trade => trade.SellerFee).HasColumnName("seller_fee").HasPrecision(28, 8);
        builder.Property(trade => trade.FeeRate).HasColumnName("fee_rate").HasPrecision(10, 6);
        builder.Property(trade => trade.TakerSide).HasColumnName("taker_side").HasConversion<string>().HasMaxLength(16);
        builder.Property(trade => trade.ExecutedAt).HasColumnName("executed_at");
        builder.HasIndex(trade => new { trade.Symbol, trade.ExecutedAt });
        builder.HasIndex(trade => trade.BuyerAccountId);
        builder.HasIndex(trade => trade.SellerAccountId);
    }
}
