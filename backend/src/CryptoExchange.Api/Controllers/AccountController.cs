using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using CryptoExchange.Api.Extensions;
using CryptoExchange.Application.Common;
using CryptoExchange.Application.Features.Accounts;
using CryptoExchange.Domain.Common;

namespace CryptoExchange.Api.Controllers;

[ApiController]
[Route("api/v1/account")]
public sealed class AccountController : ControllerBase
{
    private const string RefreshCookieName = "vx_rt";
    private const string RefreshCookiePath = "/api/v1/account";

    private readonly AccountService _accountService;

    public AccountController(AccountService accountService)
    {
        _accountService = accountService;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("account")]
    public async Task<ActionResult<ApiResponse<AccountSessionDto>>> RegisterAsync(
        [FromBody] RegisterAccountRequest request,
        CancellationToken cancellationToken)
    {
        AccountSessionWithCookie issued = await _accountService.RegisterAsync(request, cancellationToken);

        WriteRefreshCookie(issued.RawRefreshToken, issued.RefreshExpiresAt);

        return Ok(ApiResponse<AccountSessionDto>.Ok(issued.Session));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("account")]
    public async Task<ActionResult<ApiResponse<AccountSessionDto>>> LoginAsync(
        [FromBody] LoginAccountRequest request,
        CancellationToken cancellationToken)
    {
        AccountSessionWithCookie issued = await _accountService.LoginAsync(request, cancellationToken);

        WriteRefreshCookie(issued.RawRefreshToken, issued.RefreshExpiresAt);

        return Ok(ApiResponse<AccountSessionDto>.Ok(issued.Session));
    }

    [HttpGet("session-status")]
    [AllowAnonymous]
    public ActionResult<ApiResponse<SessionStatusDto>> GetSessionStatus()
    {
        bool hasSession = !string.IsNullOrWhiteSpace(Request.Cookies[RefreshCookieName]);

        return Ok(ApiResponse<SessionStatusDto>.Ok(new SessionStatusDto(hasSession)));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("account")]
    public async Task<ActionResult<ApiResponse<AccountSessionDto>>> RefreshAsync(
        CancellationToken cancellationToken)
    {
        string? rawRefreshToken = Request.Cookies[RefreshCookieName];

        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            ClearRefreshCookie();
            throw new DomainException(
                ErrorCodes.Unauthorized,
                "登入工作階段已失效，請重新登入",
                StatusCodes.Status401Unauthorized);
        }

        try
        {
            AccountSessionWithCookie issued = await _accountService.RefreshAsync(rawRefreshToken, cancellationToken);

            WriteRefreshCookie(issued.RawRefreshToken, issued.RefreshExpiresAt);

            return Ok(ApiResponse<AccountSessionDto>.Ok(issued.Session));
        }
        catch (DomainException ex) when (ex.HttpStatusCode == StatusCodes.Status401Unauthorized)
        {
            ClearRefreshCookie();
            throw;
        }
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<bool>>> LogoutAsync(
        CancellationToken cancellationToken)
    {
        string? rawRefreshToken = Request.Cookies[RefreshCookieName];

        await _accountService.LogoutAsync(rawRefreshToken, cancellationToken);
        ClearRefreshCookie();

        return Ok(ApiResponse<bool>.Ok(true));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<AccountProfileDto>>> GetMeAsync(
        CancellationToken cancellationToken)
    {
        Guid accountId = User.GetAccountId();
        AccountProfileDto profile = await _accountService.GetProfileAsync(accountId, cancellationToken);

        return Ok(ApiResponse<AccountProfileDto>.Ok(profile));
    }

    private void WriteRefreshCookie(string rawRefreshToken, DateTimeOffset expiresAt)
    {
        Response.Cookies.Append(RefreshCookieName, rawRefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = RefreshCookiePath,
            Expires = expiresAt
        });
    }

    private void ClearRefreshCookie()
    {
        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = RefreshCookiePath
        });
    }
}
