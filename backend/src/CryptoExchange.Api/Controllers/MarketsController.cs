using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using CryptoExchange.Application.Common;
using CryptoExchange.Application.Features.Markets;

namespace CryptoExchange.Api.Controllers;

[ApiController]
[Route("api/v1/markets")]
[AllowAnonymous]
public sealed class MarketsController : ControllerBase
{
    private readonly MarketQueryService _marketQueryService;

    public MarketsController(MarketQueryService marketQueryService)
    {
        _marketQueryService = marketQueryService;
    }

    [HttpGet("tickers")]
    [OutputCache(PolicyName = "PublicMarkets")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TickerDto>>>> GetTickersAsync(
        CancellationToken cancellationToken)
    {
        IReadOnlyList<TickerDto> tickers = await _marketQueryService.GetTickersAsync(cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<TickerDto>>.Ok(tickers));
    }

    [HttpGet("{symbol}/orderbook")]
    public async Task<ActionResult<ApiResponse<OrderBookDto>>> GetOrderBookAsync(
        string symbol,
        [FromQuery] int depth = 15,
        CancellationToken cancellationToken = default)
    {
        OrderBookDto orderBook = await _marketQueryService.GetOrderBookAsync(symbol, depth, cancellationToken);

        return Ok(ApiResponse<OrderBookDto>.Ok(orderBook));
    }

    [HttpGet("{symbol}/trades")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<MarketTradeDto>>>> GetRecentTradesAsync(
        string symbol,
        [FromQuery] int limit = 40,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<MarketTradeDto> trades = await _marketQueryService.GetRecentTradesAsync(symbol, limit, cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<MarketTradeDto>>.Ok(trades));
    }

    [HttpGet("{symbol}/klines")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<KlineDto>>>> GetKlinesAsync(
        string symbol,
        [FromQuery] string interval = "1m",
        [FromQuery] int limit = 200,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<KlineDto> klines = await _marketQueryService.GetKlinesAsync(symbol, interval, limit, cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<KlineDto>>.Ok(klines));
    }
}
