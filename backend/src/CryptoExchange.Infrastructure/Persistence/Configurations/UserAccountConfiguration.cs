using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CryptoExchange.Domain.Accounts;

namespace CryptoExchange.Infrastructure.Persistence.Configurations;

public sealed class UserAccountConfiguration : IEntityTypeConfiguration<UserAccount>
{
    public void Configure(EntityTypeBuilder<UserAccount> builder)
    {
        builder.ToTable("user_accounts");
        builder.HasKey(account => account.Id);
        builder.Property(account => account.Id).HasColumnName("id");
        builder.Property(account => account.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
        builder.Property(account => account.PasswordHash).HasColumnName("password_hash").HasMaxLength(512).IsRequired();
        builder.Property(account => account.Nickname).HasColumnName("nickname").HasMaxLength(100).IsRequired();
        builder.Property(account => account.IsSystemAccount).HasColumnName("is_system_account");
        builder.Property(account => account.CreatedAt).HasColumnName("created_at");
        builder.HasIndex(account => account.Email).IsUnique();
        builder.Ignore(account => account.DomainEvents);
    }
}
