using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CryptoExchange.Api.Extensions;
using CryptoExchange.Application.Common;
using CryptoExchange.Application.Features.Analytics;

namespace CryptoExchange.Api.Controllers;

[ApiController]
[Route("api/v1/analytics")]
[Authorize]
public sealed class AnalyticsController : ControllerBase
{
    private readonly AnalyticsService _analyticsService;

    public AnalyticsController(AnalyticsService analyticsService)
    {
        _analyticsService = analyticsService;
    }

    [HttpGet("portfolio")]
    public async Task<ActionResult<ApiResponse<PortfolioAnalyticsDto>>> GetPortfolioAsync(
        CancellationToken cancellationToken)
    {
        Guid accountId = User.GetAccountId();
        PortfolioAnalyticsDto report = await _analyticsService.GetPortfolioAnalyticsAsync(
            accountId,
            cancellationToken);

        return Ok(ApiResponse<PortfolioAnalyticsDto>.Ok(report));
    }
}
