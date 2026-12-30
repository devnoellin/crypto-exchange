using CryptoExchange.Application.Features.Alerts;
using CryptoExchange.Application.Features.Markets;
using CryptoExchange.Application.Features.Orders;
using CryptoExchange.Application.Features.Wallets;

namespace CryptoExchange.Application.Ports;

public interface IMarketBroadcaster
{
    Task BroadcastTickerAsync(TickerDto ticker, CancellationToken cancellationToken = default);

    Task BroadcastOrderBookAsync(OrderBookDto orderBook, CancellationToken cancellationToken = default);

    Task BroadcastTradeAsync(MarketTradeDto trade, CancellationToken cancellationToken = default);

    Task BroadcastKlineAsync(KlineUpdateDto klineUpdate, CancellationToken cancellationToken = default);

    Task NotifyUserOrderAsync(Guid accountId, OrderDto order, CancellationToken cancellationToken = default);

    Task NotifyUserBalancesAsync(
        Guid accountId,
        IReadOnlyList<WalletBalanceDto> balances,
        CancellationToken cancellationToken = default);

    Task NotifyPriceAlertTriggeredAsync(
        Guid accountId,
        PriceAlertDto alert,
        CancellationToken cancellationToken = default);
}
