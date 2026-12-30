using Microsoft.AspNetCore.SignalR;
using CryptoExchange.Api.Hubs;
using CryptoExchange.Application.Features.Alerts;
using CryptoExchange.Application.Features.Markets;
using CryptoExchange.Application.Features.Orders;
using CryptoExchange.Application.Features.Wallets;
using CryptoExchange.Application.Ports;

namespace CryptoExchange.Api.Services;

public sealed class SignalRMarketBroadcaster : IMarketBroadcaster
{
    private readonly IHubContext<MarketHub> _hubContext;

    public SignalRMarketBroadcaster(IHubContext<MarketHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task BroadcastTickerAsync(TickerDto ticker, CancellationToken cancellationToken = default)
    {
        return _hubContext.Clients.All.SendAsync("TickerUpdated", ticker, cancellationToken);
    }

    public Task BroadcastOrderBookAsync(OrderBookDto orderBook, CancellationToken cancellationToken = default)
    {
        string group = MarketHub.GetSymbolGroupName(orderBook.Symbol);

        return _hubContext.Clients.Group(group).SendAsync("OrderBookUpdated", orderBook, cancellationToken);
    }

    public Task BroadcastTradeAsync(MarketTradeDto trade, CancellationToken cancellationToken = default)
    {
        string group = MarketHub.GetSymbolGroupName(trade.Symbol);

        return _hubContext.Clients.Group(group).SendAsync("TradeExecuted", trade, cancellationToken);
    }

    public Task BroadcastKlineAsync(KlineUpdateDto klineUpdate, CancellationToken cancellationToken = default)
    {
        string group = MarketHub.GetSymbolGroupName(klineUpdate.Symbol);

        return _hubContext.Clients.Group(group).SendAsync("KlineUpdated", klineUpdate, cancellationToken);
    }

    public Task NotifyUserOrderAsync(Guid accountId, OrderDto order, CancellationToken cancellationToken = default)
    {
        string group = MarketHub.GetAccountGroupName(accountId.ToString());

        return _hubContext.Clients.Group(group).SendAsync("UserOrderUpdated", order, cancellationToken);
    }

    public Task NotifyUserBalancesAsync(
        Guid accountId,
        IReadOnlyList<WalletBalanceDto> balances,
        CancellationToken cancellationToken = default)
    {
        string group = MarketHub.GetAccountGroupName(accountId.ToString());

        return _hubContext.Clients.Group(group).SendAsync("BalanceUpdated", balances, cancellationToken);
    }

    public Task NotifyPriceAlertTriggeredAsync(
        Guid accountId,
        PriceAlertDto alert,
        CancellationToken cancellationToken = default)
    {
        string group = MarketHub.GetAccountGroupName(accountId.ToString());

        return _hubContext.Clients.Group(group).SendAsync("PriceAlertTriggered", alert, cancellationToken);
    }
}
