using CryptoExchange.Application.Features.Markets;
using CryptoExchange.Domain.Orders;

namespace CryptoExchange.Application.Features.Orders;

/// <summary>
/// 委託與個人成交唯讀查詢服務（CQRS 查詢側）。
/// </summary>
public sealed class OrderQueryService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IMarketRepository _marketRepository;

    public OrderQueryService(
        IOrderRepository orderRepository,
        IMarketRepository marketRepository)
    {
        _orderRepository = orderRepository;
        _marketRepository = marketRepository;
    }

    public async Task<IReadOnlyList<OrderDto>> GetOpenOrdersAsync(
        Guid accountId,
        string? symbol,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Order> orders = await _orderRepository.GetOpenOrdersAsync(accountId, symbol, cancellationToken);

        return orders.Select(MapOrderDto).ToList();
    }

    public async Task<IReadOnlyList<OrderDto>> GetOrderHistoryAsync(
        Guid accountId,
        string? symbol,
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        int clampedLimit = Math.Clamp(limit, 1, 200);
        IReadOnlyList<Order> orders = await _orderRepository.GetOrderHistoryAsync(
            accountId,
            symbol,
            clampedLimit,
            cancellationToken);

        return orders.Select(MapOrderDto).ToList();
    }

    public async Task<IReadOnlyList<UserTradeDto>> GetUserTradesAsync(
        Guid accountId,
        string? symbol,
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        int clampedLimit = Math.Clamp(limit, 1, 200);
        IReadOnlyList<Trade> trades = await _marketRepository.GetUserTradesAsync(
            accountId,
            symbol,
            clampedLimit,
            cancellationToken);

        return trades.Select(trade =>
        {
            bool isBuyer = trade.BuyerAccountId == accountId;
            Guid orderId = isBuyer ? trade.BuyOrderId : trade.SellOrderId;
            string side = isBuyer ? OrderSide.Buy.ToString() : OrderSide.Sell.ToString();
            string[] parts = trade.Symbol.Split('_');
            string baseAsset = parts.Length > 0 ? parts[0] : trade.Symbol;
            string quoteAsset = parts.Length > 1 ? parts[1] : "USDT";
            decimal fee = isBuyer ? trade.BuyerFee : trade.SellerFee;
            string feeAsset = isBuyer ? baseAsset : quoteAsset;

            return new UserTradeDto(
                trade.Id,
                orderId,
                trade.Symbol,
                side,
                trade.Price,
                trade.Quantity,
                Math.Round(trade.Price * trade.Quantity, 4, MidpointRounding.AwayFromZero),
                fee,
                feeAsset,
                trade.ExecutedAt);
        }).ToList();
    }

    public static OrderDto MapOrderDto(Order order)
    {
        return new OrderDto(
            order.Id,
            order.ClientOrderId,
            order.Symbol,
            order.Side.ToString(),
            order.Type.ToString(),
            order.Price,
            order.StopPrice,
            order.TriggerDirection.ToString(),
            order.Quantity,
            order.FilledQuantity,
            order.RemainingQuantity,
            order.AveragePrice,
            order.Status.ToString(),
            order.CreatedAt,
            order.UpdatedAt);
    }
}
