using CryptoExchange.Domain.Orders;

namespace CryptoExchange.Application.Features.Orders;

public interface IOrderRepository
{
    Task<Order?> FindByIdForUpdateAsync(Guid orderId, CancellationToken cancellationToken = default);

    Task<Dictionary<Guid, Order>> LockAndGetByIdsAsync(
        IEnumerable<Guid> orderIds,
        CancellationToken cancellationToken = default);

    Task<Order?> FindByClientOrderIdAsync(
        Guid accountId,
        string clientOrderId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> GetOpenOrdersAsync(
        Guid accountId,
        string? symbol,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> GetOrderHistoryAsync(
        Guid accountId,
        string? symbol,
        int limit,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> GetAllActiveOrdersAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> GetPendingTriggerOrdersBySymbolAsync(
        string symbol,
        CancellationToken cancellationToken = default);

    Task AddAsync(Order order, CancellationToken cancellationToken = default);
}
