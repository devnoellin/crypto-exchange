using CryptoExchange.Domain.Common;

namespace CryptoExchange.Domain.Accounts;

public sealed class UserAccount : AggregateRoot
{
    public string Email { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public string Nickname { get; private set; } = string.Empty;

    public bool IsSystemAccount { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    // 供 EF Core 反序列化使用
    private UserAccount()
    {
    }

    private UserAccount(
        Guid id,
        string email,
        string passwordHash,
        string nickname,
        bool isSystemAccount,
        DateTimeOffset? utcNow = null)
    {
        Id = id;
        Email = email;
        PasswordHash = passwordHash;
        Nickname = nickname;
        IsSystemAccount = isSystemAccount;
        CreatedAt = utcNow ?? DateTimeOffset.UtcNow;
    }

    public static UserAccount Create(
        string email,
        string passwordHash,
        string nickname,
        bool isSystemAccount = false,
        DateTimeOffset? utcNow = null)
    {
        string normalizedEmail = email.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(normalizedEmail) || !normalizedEmail.Contains('@'))
        {
            throw new DomainException(ErrorCodes.ValidationError, "Email 格式不正確");
        }

        string trimmedNickname = nickname.Trim();

        if (string.IsNullOrWhiteSpace(trimmedNickname))
        {
            throw new DomainException(ErrorCodes.ValidationError, "暱稱不可為空");
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException(ErrorCodes.ValidationError, "密碼雜湊不可為空");
        }

        return new UserAccount(Guid.NewGuid(), normalizedEmail, passwordHash, trimmedNickname, isSystemAccount, utcNow);
    }

    public static UserAccount CreateSystemAccount(
        Guid fixedId,
        string email,
        string nickname,
        DateTimeOffset? utcNow = null)
    {
        return new UserAccount(fixedId, email.Trim().ToLowerInvariant(), "SYSTEM_ACCOUNT", nickname, true, utcNow);
    }
}
