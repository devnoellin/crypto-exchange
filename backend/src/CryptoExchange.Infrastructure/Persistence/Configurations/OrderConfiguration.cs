using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CryptoExchange.Domain.Orders;

namespace CryptoExchange.Infrastructure.Persistence.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(order => order.Id);
        builder.Property(order => order.Id).HasColumnName("id");
        builder.Property(order => order.AccountId).HasColumnName("account_id");
        builder.Property(order => order.ClientOrderId).HasColumnName("client_order_id").HasMaxLength(64);
        builder.Property(order => order.Symbol).HasColumnName("symbol").HasMaxLength(24).IsRequired();
        builder.Property(order => order.Side).HasColumnName("side").HasConversion<string>().HasMaxLength(16);
        builder.Property(order => order.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(16);
        builder.Property(order => order.Price).HasColumnName("price").HasPrecision(28, 8);
        builder.Property(order => order.StopPrice).HasColumnName("stop_price").HasPrecision(28, 8);
        builder.Property(order => order.TriggerDirection).HasColumnName("trigger_direction").HasConversion<string>().HasMaxLength(16);
        builder.Property(order => order.Quantity).HasColumnName("quantity").HasPrecision(28, 8);
        builder.Property(order => order.FilledQuantity).HasColumnName("filled_quantity").HasPrecision(28, 8);
        builder.Property(order => order.CumulativeQuoteQuantity).HasColumnName("cumulative_quote_quantity").HasPrecision(28, 8);
        builder.Property(order => order.RemainingLockedAmount).HasColumnName("remaining_locked_amount").HasPrecision(28, 8);
        builder.Property(order => order.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(24);
        builder.Property(order => order.Version).HasColumnName("version").IsConcurrencyToken();
        builder.Property(order => order.CreatedAt).HasColumnName("created_at");
        builder.Property(order => order.UpdatedAt).HasColumnName("updated_at");
        builder.HasIndex(order => new { order.AccountId, order.ClientOrderId })
            .IsUnique()
            .HasFilter("client_order_id IS NOT NULL");
        builder.HasIndex(order => new { order.AccountId, order.Status, order.CreatedAt });
        builder.HasIndex(order => new { order.Symbol, order.Status });
        builder.Ignore(order => order.DomainEvents);
        builder.Ignore(order => order.RemainingQuantity);
        builder.Ignore(order => order.AveragePrice);
        builder.Ignore(order => order.IsActive);
        builder.Ignore(order => order.IsPendingTrigger);
    }
}
