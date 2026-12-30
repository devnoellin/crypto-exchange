using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using CryptoExchange.Application.Common;
using CryptoExchange.Application.Ports;

namespace CryptoExchange.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly ExchangeDbContext _dbContext;
    private IDbContextTransaction? _currentTransaction;

    public UnitOfWork(ExchangeDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_currentTransaction is not null)
        {
            return;
        }

        _currentTransaction = await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException("偵測到樂觀鎖版本衝突（資料已被其他交易更新）", ex);
        }
        catch (PostgresException ex) when (ex.SqlState is "40P01" or "40001")
        {
            // 40P01: deadlock_detected, 40001: serialization_failure
            throw new ConcurrencyConflictException("偵測到 PostgreSQL 交易鎖衝突，觸發安全重試", ex);
        }
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_currentTransaction is null)
        {
            return;
        }

        await _currentTransaction.CommitAsync(cancellationToken);
        await _currentTransaction.DisposeAsync();
        _currentTransaction = null;
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_currentTransaction is null)
        {
            return;
        }

        await _currentTransaction.RollbackAsync(cancellationToken);
        await _currentTransaction.DisposeAsync();
        _currentTransaction = null;
    }

    public void ClearChangeTracker()
    {
        _dbContext.ChangeTracker.Clear();
    }
}
