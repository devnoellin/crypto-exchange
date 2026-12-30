using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CryptoExchange.Api.Extensions;
using CryptoExchange.Application.Common;
using CryptoExchange.Application.Features.Alerts;

namespace CryptoExchange.Api.Controllers;

[ApiController]
[Route("api/v1/alerts")]
[Authorize]
public sealed class PriceAlertsController : ControllerBase
{
    private readonly PriceAlertService _alertService;

    public PriceAlertsController(PriceAlertService alertService)
    {
        _alertService = alertService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PriceAlertDto>>>> GetAlertsAsync(
        CancellationToken cancellationToken)
    {
        Guid accountId = User.GetAccountId();
        IReadOnlyList<PriceAlertDto> alerts = await _alertService.GetUserAlertsAsync(accountId, cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<PriceAlertDto>>.Ok(alerts));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<PriceAlertDto>>> CreateAlertAsync(
        [FromBody] CreatePriceAlertRequest request,
        CancellationToken cancellationToken)
    {
        Guid accountId = User.GetAccountId();
        PriceAlertDto created = await _alertService.CreateAlertAsync(accountId, request, cancellationToken);

        return Ok(ApiResponse<PriceAlertDto>.Ok(created));
    }

    [HttpDelete("{alertId:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteAlertAsync(
        Guid alertId,
        CancellationToken cancellationToken)
    {
        Guid accountId = User.GetAccountId();

        await _alertService.DeleteAlertAsync(accountId, alertId, cancellationToken);

        return Ok(ApiResponse<object>.Ok(new { deleted = true }));
    }
}
