using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using CryptoExchange.Api.Extensions;
using CryptoExchange.Application.Common;
using CryptoExchange.Application.Features.Orders;

namespace CryptoExchange.Api.Controllers;

[ApiController]
[Route("api/v1/orders")]
[Authorize]
public sealed class OrdersController : ControllerBase
{
    private readonly OrderCommandService _orderCommandService;
    private readonly OrderQueryService _orderQueryService;

    public OrdersController(
        OrderCommandService orderCommandService,
        OrderQueryService orderQueryService)
    {
        _orderCommandService = orderCommandService;
        _orderQueryService = orderQueryService;
    }

    [HttpPost]
    [EnableRateLimiting("order")]
    public async Task<ActionResult<ApiResponse<OrderDto>>> PlaceOrderAsync(
        [FromBody] PlaceOrderRequest request,
        CancellationToken cancellationToken)
    {
        Guid accountId = User.GetAccountId();
        OrderDto order = await _orderCommandService.PlaceOrderAsync(accountId, request, true, cancellationToken);

        return Ok(ApiResponse<OrderDto>.Ok(order));
    }

    [HttpDelete("{orderId:guid}")]
    [EnableRateLimiting("order")]
    public async Task<ActionResult<ApiResponse<OrderDto>>> CancelOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        Guid accountId = User.GetAccountId();
        OrderDto cancelled = await _orderCommandService.CancelOrderAsync(accountId, orderId, true, cancellationToken);

        return Ok(ApiResponse<OrderDto>.Ok(cancelled));
    }

    [HttpDelete("open")]
    [EnableRateLimiting("order")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<OrderDto>>>> CancelAllOpenOrdersAsync(
        [FromQuery] string? symbol,
        CancellationToken cancellationToken)
    {
        Guid accountId = User.GetAccountId();
        IReadOnlyList<OrderDto> cancelled = await _orderCommandService.CancelAllOpenOrdersAsync(
            accountId,
            symbol,
            cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<OrderDto>>.Ok(cancelled));
    }

    [HttpGet("open")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<OrderDto>>>> GetOpenOrdersAsync(
        [FromQuery] string? symbol,
        CancellationToken cancellationToken)
    {
        Guid accountId = User.GetAccountId();
        IReadOnlyList<OrderDto> orders = await _orderQueryService.GetOpenOrdersAsync(accountId, symbol, cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<OrderDto>>.Ok(orders));
    }

    [HttpGet("history")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<OrderDto>>>> GetOrderHistoryAsync(
        [FromQuery] string? symbol,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        Guid accountId = User.GetAccountId();
        IReadOnlyList<OrderDto> orders = await _orderQueryService.GetOrderHistoryAsync(
            accountId,
            symbol,
            limit,
            cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<OrderDto>>.Ok(orders));
    }

    [HttpGet("trades")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UserTradeDto>>>> GetUserTradesAsync(
        [FromQuery] string? symbol,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        Guid accountId = User.GetAccountId();
        IReadOnlyList<UserTradeDto> trades = await _orderQueryService.GetUserTradesAsync(
            accountId,
            symbol,
            limit,
            cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<UserTradeDto>>.Ok(trades));
    }
}
