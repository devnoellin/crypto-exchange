using CryptoExchange.Domain.Common;

namespace CryptoExchange.Domain.Accounts;

public sealed class RefreshToken : Entity
{
    public Guid AccountId { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    // 供 EF Core 反序列化使用
    private RefreshToken()
    {
    }

    private RefreshToken(
        Guid id,
        Guid accountId,
        string tokenHash,
        DateTimeOffset expiresAt,
        DateTimeOffset createdAt)
    {
        Id = id;
        AccountId = accountId;
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
        CreatedAt = createdAt;
    }

    public static RefreshToken Create(
        Guid accountId,
        string tokenHash,
        DateTimeOffset expiresAt,
        DateTimeOffset createdAt)
    {
        if (accountId == Guid.Empty)
        {
            throw new DomainException(ErrorCodes.ValidationError, "帳號識別碼不可為空");
        }

        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            throw new DomainException(ErrorCodes.ValidationError, "Refresh Token 雜湊不可為空");
        }

        if (expiresAt <= createdAt)
        {
            throw new DomainException(ErrorCodes.ValidationError, "Refresh Token 到期時間必須晚於建立時間");
        }

        return new RefreshToken(Guid.NewGuid(), accountId, tokenHash, expiresAt, createdAt);
    }

    public bool IsActive(DateTimeOffset utcNow)
    {
        return RevokedAt is null && ExpiresAt > utcNow;
    }

    public void Revoke(DateTimeOffset utcNow)
    {
        if (RevokedAt is null)
        {
            RevokedAt = utcNow;
        }
    }
}
