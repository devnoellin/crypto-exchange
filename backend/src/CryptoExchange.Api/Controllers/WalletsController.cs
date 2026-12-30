using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using CryptoExchange.Api.Extensions;
using CryptoExchange.Application.Common;
using CryptoExchange.Application.Features.Wallets;

namespace CryptoExchange.Api.Controllers;

[ApiController]
[Route("api/v1/wallets")]
[Authorize]
public sealed class WalletsController : ControllerBase
{
    private readonly WalletService _walletService;

    public WalletsController(WalletService walletService)
    {
        _walletService = walletService;
    }

    [HttpGet("balances")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<WalletBalanceDto>>>> GetBalancesAsync(
        CancellationToken cancellationToken)
    {
        Guid accountId = User.GetAccountId();
        IReadOnlyList<WalletBalanceDto> balances = await _walletService.GetBalancesAsync(accountId, cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<WalletBalanceDto>>.Ok(balances));
    }

    [HttpGet("ledgers")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<WalletLedgerDto>>>> GetLedgersAsync(
        [FromQuery] string? asset,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        Guid accountId = User.GetAccountId();
        IReadOnlyList<WalletLedgerDto> ledgers = await _walletService.GetLedgersAsync(
            accountId,
            asset,
            limit,
            cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<WalletLedgerDto>>.Ok(ledgers));
    }

    [HttpPost("deposit")]
    [EnableRateLimiting("deposit")]
    public async Task<ActionResult<ApiResponse<WalletBalanceDto>>> DepositAsync(
        [FromBody] DepositRequest request,
        CancellationToken cancellationToken)
    {
        Guid accountId = User.GetAccountId();
        WalletBalanceDto updated = await _walletService.DepositAsync(accountId, request, cancellationToken);

        return Ok(ApiResponse<WalletBalanceDto>.Ok(updated));
    }
}
