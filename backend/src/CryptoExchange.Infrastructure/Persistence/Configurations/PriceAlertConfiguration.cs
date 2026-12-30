using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CryptoExchange.Domain.Automation;

namespace CryptoExchange.Infrastructure.Persistence.Configurations;

public sealed class PriceAlertConfiguration : IEntityTypeConfiguration<PriceAlert>
{
    public void Configure(EntityTypeBuilder<PriceAlert> builder)
    {
        builder.ToTable("price_alerts");
        builder.HasKey(alert => alert.Id);
        builder.Property(alert => alert.Id).HasColumnName("id");
        builder.Property(alert => alert.AccountId).HasColumnName("account_id");
        builder.Property(alert => alert.Symbol).HasColumnName("symbol").HasMaxLength(24).IsRequired();
        builder.Property(alert => alert.Condition).HasColumnName("condition").HasConversion<string>().HasMaxLength(16);
        builder.Property(alert => alert.TargetPrice).HasColumnName("target_price").HasPrecision(28, 8);
        builder.Property(alert => alert.Note).HasColumnName("note").HasMaxLength(200);
        builder.Property(alert => alert.IsTriggered).HasColumnName("is_triggered");
        builder.Property(alert => alert.TriggeredPrice).HasColumnName("triggered_price").HasPrecision(28, 8);
        builder.Property(alert => alert.CreatedAt).HasColumnName("created_at");
        builder.Property(alert => alert.TriggeredAt).HasColumnName("triggered_at");
        builder.HasIndex(alert => new { alert.Symbol, alert.IsTriggered });
        builder.HasIndex(alert => new { alert.AccountId, alert.CreatedAt });
        builder.Ignore(alert => alert.DomainEvents);
    }
}
