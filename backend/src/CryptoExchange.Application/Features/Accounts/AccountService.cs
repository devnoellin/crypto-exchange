using System.Security.Cryptography;
using System.Text;
using CryptoExchange.Application.Features.Wallets;
using CryptoExchange.Application.Ports;
using CryptoExchange.Domain.Accounts;
using CryptoExchange.Domain.Common;
using CryptoExchange.Domain.Wallets;

namespace CryptoExchange.Application.Features.Accounts;

public sealed class AccountService
{
    private const int MinPasswordLength = 6;
    private const int RefreshTokenByteLength = 32;

    private static readonly TimeSpan RefreshTokenTtl = TimeSpan.FromDays(7);

    private static readonly IReadOnlyDictionary<string, decimal> InitialAccountGrants =
        new Dictionary<string, decimal>
        {
            ["USDT"] = 100_000m,
            ["BTC"] = 0.5m,
            ["ETH"] = 5m,
            ["SOL"] = 50m,
            ["BNB"] = 20m,
            ["DOGE"] = 10_000m
        };

    private readonly IAccountRepository _accountRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly TimeProvider _timeProvider;

    public AccountService(
        IAccountRepository accountRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IWalletRepository walletRepository,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        TimeProvider timeProvider)
    {
        _accountRepository = accountRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _walletRepository = walletRepository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _timeProvider = timeProvider;
    }

    public async Task<AccountSessionWithCookie> RegisterAsync(
        RegisterAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < MinPasswordLength)
        {
            throw new DomainException(
                ErrorCodes.ValidationError,
                $"密碼長度至少需 {MinPasswordLength} 個字元");
        }

        string normalizedEmail = request.Email.Trim().ToLowerInvariant();
        UserAccount? existingAccount = await _accountRepository.FindByEmailAsync(normalizedEmail, cancellationToken);

        if (existingAccount is not null)
        {
            throw new DomainException(ErrorCodes.AccountEmailExists, "此 Email 已被註冊", 409);
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        string passwordHash = _passwordHasher.HashPassword(request.Password);
        UserAccount newAccount = UserAccount.Create(normalizedEmail, passwordHash, request.Nickname, utcNow: now);
        (List<WalletBalance> initialBalances, List<WalletLedger> initialLedgers) = BuildInitialWallets(newAccount.Id, now);
        (RefreshToken refreshToken, string rawRefreshToken, DateTimeOffset refreshExpiresAt) =
            CreateRefreshTokenEntry(newAccount.Id, now);

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            await _accountRepository.AddAsync(newAccount, cancellationToken);
            await _walletRepository.AddRangeAsync(initialBalances, cancellationToken);
            await _walletRepository.AddLedgerRangeAsync(initialLedgers, cancellationToken);
            await _refreshTokenRepository.AddAsync(refreshToken, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }

        return BuildSessionWithCookie(newAccount, rawRefreshToken, refreshExpiresAt);
    }

    public async Task<AccountSessionWithCookie> LoginAsync(
        LoginAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        string normalizedEmail = request.Email.Trim().ToLowerInvariant();
        UserAccount? account = await _accountRepository.FindByEmailAsync(normalizedEmail, cancellationToken);

        if (account is null || account.IsSystemAccount)
        {
            throw new DomainException(ErrorCodes.InvalidCredentials, "帳號或密碼錯誤", 401);
        }

        bool isPasswordValid = _passwordHasher.VerifyPassword(request.Password, account.PasswordHash);

        if (!isPasswordValid)
        {
            throw new DomainException(ErrorCodes.InvalidCredentials, "帳號或密碼錯誤", 401);
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        (RefreshToken refreshToken, string rawRefreshToken, DateTimeOffset refreshExpiresAt) =
            CreateRefreshTokenEntry(account.Id, now);

        await _refreshTokenRepository.AddAsync(refreshToken, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return BuildSessionWithCookie(account, rawRefreshToken, refreshExpiresAt);
    }

    public async Task<AccountSessionWithCookie> RefreshAsync(
        string rawRefreshToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            throw new DomainException(ErrorCodes.Unauthorized, "登入工作階段已失效，請重新登入", 401);
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        string tokenHash = ComputeTokenHash(rawRefreshToken);
        RefreshToken? existingToken = await _refreshTokenRepository.FindByTokenHashAsync(tokenHash, cancellationToken);

        if (existingToken is null || !existingToken.IsActive(now))
        {
            throw new DomainException(ErrorCodes.Unauthorized, "登入工作階段已失效，請重新登入", 401);
        }

        UserAccount? account = await _accountRepository.FindByIdAsync(existingToken.AccountId, cancellationToken);

        if (account is null || account.IsSystemAccount)
        {
            throw new DomainException(ErrorCodes.Unauthorized, "找不到帳號資料", 401);
        }

        (RefreshToken nextRefreshToken, string nextRawRefreshToken, DateTimeOffset nextRefreshExpiresAt) =
            CreateRefreshTokenEntry(account.Id, now);

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            existingToken.Revoke(now);
            await _refreshTokenRepository.AddAsync(nextRefreshToken, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }

        return BuildSessionWithCookie(account, nextRawRefreshToken, nextRefreshExpiresAt);
    }

    public async Task LogoutAsync(
        string? rawRefreshToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return;
        }

        string tokenHash = ComputeTokenHash(rawRefreshToken);
        RefreshToken? existingToken = await _refreshTokenRepository.FindByTokenHashAsync(tokenHash, cancellationToken);

        if (existingToken is null)
        {
            return;
        }

        existingToken.Revoke(_timeProvider.GetUtcNow());
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<AccountProfileDto> GetProfileAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        UserAccount? account = await _accountRepository.FindByIdAsync(accountId, cancellationToken);

        if (account is null)
        {
            throw new DomainException(ErrorCodes.Unauthorized, "找不到帳號資料", 401);
        }

        return new AccountProfileDto(account.Id, account.Email, account.Nickname, account.CreatedAt);
    }

    private static (List<WalletBalance> Balances, List<WalletLedger> Ledgers) BuildInitialWallets(
        Guid accountId,
        DateTimeOffset now)
    {
        List<WalletBalance> balances = [];
        List<WalletLedger> ledgers = [];

        foreach (KeyValuePair<string, decimal> grant in InitialAccountGrants)
        {
            WalletBalance wallet = WalletBalance.Create(accountId, grant.Key, grant.Value, now);

            balances.Add(wallet);
            ledgers.Add(WalletLedger.Record(
                accountId,
                grant.Key,
                WalletTransactionType.InitialGrant,
                grant.Value,
                wallet.Available,
                wallet.Locked,
                "INITIAL_GRANT",
                now));
        }

        return (balances, ledgers);
    }

    private static (RefreshToken Entity, string RawToken, DateTimeOffset ExpiresAt) CreateRefreshTokenEntry(
        Guid accountId,
        DateTimeOffset now)
    {
        string rawRefreshToken = GenerateRawRefreshToken();
        DateTimeOffset refreshExpiresAt = now + RefreshTokenTtl;
        RefreshToken refreshToken = RefreshToken.Create(
            accountId,
            ComputeTokenHash(rawRefreshToken),
            refreshExpiresAt,
            now);

        return (refreshToken, rawRefreshToken, refreshExpiresAt);
    }

    private static string GenerateRawRefreshToken()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(RefreshTokenByteLength);

        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static string ComputeTokenHash(string rawToken)
    {
        byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));

        return Convert.ToHexString(hashBytes);
    }

    private AccountSessionWithCookie BuildSessionWithCookie(
        UserAccount account,
        string rawRefreshToken,
        DateTimeOffset refreshExpiresAt)
    {
        (string accessToken, DateTimeOffset expiresAt) = _jwtTokenGenerator.GenerateToken(account);
        AccountProfileDto profile = new(account.Id, account.Email, account.Nickname, account.CreatedAt);
        AccountSessionDto session = new(accessToken, expiresAt, profile);

        return new AccountSessionWithCookie(session, rawRefreshToken, refreshExpiresAt);
    }
}
