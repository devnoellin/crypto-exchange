using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CryptoExchange.Domain.Markets;

namespace CryptoExchange.Infrastructure.Persistence.Configurations;

public sealed class KlineConfiguration : IEntityTypeConfiguration<Kline>
{
    public void Configure(EntityTypeBuilder<Kline> builder)
    {
        builder.ToTable("klines");
        builder.HasKey(kline => kline.Id);
        builder.Property(kline => kline.Id).HasColumnName("id");
        builder.Property(kline => kline.Symbol).HasColumnName("symbol").HasMaxLength(24).IsRequired();
        builder.Property(kline => kline.Interval).HasColumnName("interval").HasMaxLength(8).IsRequired();
        builder.Property(kline => kline.OpenTimeUnix).HasColumnName("open_time_unix");
        builder.Property(kline => kline.Open).HasColumnName("open").HasPrecision(28, 8);
        builder.Property(kline => kline.High).HasColumnName("high").HasPrecision(28, 8);
        builder.Property(kline => kline.Low).HasColumnName("low").HasPrecision(28, 8);
        builder.Property(kline => kline.Close).HasColumnName("close").HasPrecision(28, 8);
        builder.Property(kline => kline.Volume).HasColumnName("volume").HasPrecision(28, 8);
        builder.HasIndex(kline => new { kline.Symbol, kline.Interval, kline.OpenTimeUnix }).IsUnique();
    }
}
