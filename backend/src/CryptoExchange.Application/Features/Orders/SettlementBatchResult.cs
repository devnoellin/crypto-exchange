using CryptoExchange.Domain.Orders;

namespace CryptoExchange.Application.Features.Orders;

public sealed record SettlementBatchResult(
    List<Trade> ExecutedTrades,
    List<Order> UpdatedMakerOrders);
