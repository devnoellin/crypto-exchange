using System.ComponentModel.DataAnnotations;

namespace CryptoExchange.Application.Features.Accounts;

public sealed record RegisterAccountRequest(
    [Required, EmailAddress, StringLength(255)] string Email,
    [Required, StringLength(128, MinimumLength = 6)] string Password,
    [Required, StringLength(100, MinimumLength = 1)] string Nickname);

public sealed record LoginAccountRequest(
    [Required, EmailAddress, StringLength(255)] string Email,
    [Required, StringLength(128)] string Password);

public sealed record AccountProfileDto(
    Guid Id,
    string Email,
    string Nickname,
    DateTimeOffset CreatedAt);

public sealed record AccountSessionDto(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    AccountProfileDto Account);

public sealed record SessionStatusDto(bool HasSession);

public sealed record AccountSessionWithCookie(
    AccountSessionDto Session,
    string RawRefreshToken,
    DateTimeOffset RefreshExpiresAt);
