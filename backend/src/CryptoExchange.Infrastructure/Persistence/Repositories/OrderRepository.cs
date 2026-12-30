using Microsoft.EntityFrameworkCore;
using CryptoExchange.Application.Features.Orders;
using CryptoExchange.Domain.Orders;

namespace CryptoExchange.Infrastructure.Persistence.Repositories;

public sealed class OrderRepository : IOrderRepository
{
    private readonly ExchangeDbContext _dbContext;

    public OrderRepository(ExchangeDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Order?> FindByIdForUpdateAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Orders
            .FromSqlInterpolated($"SELECT * FROM orders WHERE id = {orderId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Dictionary<Guid, Order>> LockAndGetByIdsAsync(
        IEnumerable<Guid> orderIds,
        CancellationToken cancellationToken = default)
    {
        List<Guid> sortedIds = orderIds.Distinct().OrderBy(id => id).ToList();
        Dictionary<Guid, Order> lockedOrders = [];

        foreach (Guid orderId in sortedIds)
        {
            Order? order = await _dbContext.Orders
                .FromSqlInterpolated($"SELECT * FROM orders WHERE id = {orderId} FOR UPDATE")
                .FirstOrDefaultAsync(cancellationToken);

            if (order is not null)
            {
                lockedOrders[orderId] = order;
            }
        }

        return lockedOrders;
    }

    public Task<Order?> FindByClientOrderIdAsync(
        Guid accountId,
        string clientOrderId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(
                order => order.AccountId == accountId && order.ClientOrderId == clientOrderId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetOpenOrdersAsync(
        Guid accountId,
        string? symbol,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Order> query = _dbContext.Orders
            .AsNoTracking()
            .Where(order =>
                order.AccountId == accountId &&
                (order.Status == OrderStatus.Open ||
                 order.Status == OrderStatus.PartiallyFilled ||
                 order.Status == OrderStatus.PendingTrigger));

        if (!string.IsNullOrWhiteSpace(symbol))
        {
            string normalized = symbol.Trim().ToUpperInvariant();
            query = query.Where(order => order.Symbol == normalized);
        }

        return await query
            .OrderByDescending(order => order.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetOrderHistoryAsync(
        Guid accountId,
        string? symbol,
        int limit,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Order> query = _dbContext.Orders
            .AsNoTracking()
            .Where(order => order.AccountId == accountId);

        if (!string.IsNullOrWhiteSpace(symbol))
        {
            string normalized = symbol.Trim().ToUpperInvariant();
            query = query.Where(order => order.Symbol == normalized);
        }

        return await query
            .OrderByDescending(order => order.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetAllActiveOrdersAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Orders
            .AsNoTracking()
            .Where(order => order.Status == OrderStatus.Open || order.Status == OrderStatus.PartiallyFilled)
            .OrderBy(order => order.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetPendingTriggerOrdersBySymbolAsync(
        string symbol,
        CancellationToken cancellationToken = default)
    {
        string normalized = symbol.Trim().ToUpperInvariant();

        return await _dbContext.Orders
            .AsNoTracking()
            .Where(order => order.Symbol == normalized && order.Status == OrderStatus.PendingTrigger)
            .OrderBy(order => order.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        await _dbContext.Orders.AddAsync(order, cancellationToken);
    }
}
