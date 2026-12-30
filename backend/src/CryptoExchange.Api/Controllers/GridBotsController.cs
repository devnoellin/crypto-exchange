using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using CryptoExchange.Api.Extensions;
using CryptoExchange.Application.Common;
using CryptoExchange.Application.Features.GridBots;

namespace CryptoExchange.Api.Controllers;

[ApiController]
[Route("api/v1/grid-bots")]
[Authorize]
public sealed class GridBotsController : ControllerBase
{
    private readonly GridBotService _gridBotService;

    public GridBotsController(GridBotService gridBotService)
    {
        _gridBotService = gridBotService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<GridBotDto>>>> GetBotsAsync(
        CancellationToken cancellationToken)
    {
        Guid accountId = User.GetAccountId();
        IReadOnlyList<GridBotDto> bots = await _gridBotService.GetUserBotsAsync(accountId, cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<GridBotDto>>.Ok(bots));
    }

    [HttpPost]
    [EnableRateLimiting("order")]
    public async Task<ActionResult<ApiResponse<GridBotDto>>> CreateBotAsync(
        [FromBody] CreateGridBotRequest request,
        CancellationToken cancellationToken)
    {
        Guid accountId = User.GetAccountId();
        GridBotDto bot = await _gridBotService.CreateBotAsync(accountId, request, cancellationToken);

        return Ok(ApiResponse<GridBotDto>.Ok(bot));
    }

    [HttpPost("{botId:guid}/stop")]
    [EnableRateLimiting("order")]
    public async Task<ActionResult<ApiResponse<GridBotDto>>> StopBotAsync(
        Guid botId,
        CancellationToken cancellationToken)
    {
        Guid accountId = User.GetAccountId();
        GridBotDto stopped = await _gridBotService.StopBotAsync(accountId, botId, cancellationToken);

        return Ok(ApiResponse<GridBotDto>.Ok(stopped));
    }
}
