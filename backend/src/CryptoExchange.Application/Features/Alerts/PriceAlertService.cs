using CryptoExchange.Application.Features.Markets;
using CryptoExchange.Application.Ports;
using CryptoExchange.Domain.Automation;
using CryptoExchange.Domain.Common;
using CryptoExchange.Domain.Markets;

namespace CryptoExchange.Application.Features.Alerts;

public sealed class PriceAlertService
{
    private const int MaxActiveAlertsPerUser = 20;

    private readonly IPriceAlertRepository _alertRepository;
    private readonly IMarketRepository _marketRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMarketBroadcaster _marketBroadcaster;
    private readonly TimeProvider _timeProvider;

    public PriceAlertService(
        IPriceAlertRepository alertRepository,
        IMarketRepository marketRepository,
        IUnitOfWork unitOfWork,
        IMarketBroadcaster marketBroadcaster,
        TimeProvider timeProvider)
    {
        _alertRepository = alertRepository;
        _marketRepository = marketRepository;
        _unitOfWork = unitOfWork;
        _marketBroadcaster = marketBroadcaster;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<PriceAlertDto>> GetUserAlertsAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<PriceAlert> alerts = await _alertRepository.GetByAccountIdAsync(accountId, cancellationToken);

        return alerts.Select(MapAlertDto).ToList();
    }

    public async Task<PriceAlertDto> CreateAlertAsync(
        Guid accountId,
        CreatePriceAlertRequest request,
        CancellationToken cancellationToken = default)
    {
        string normalizedSymbol = request.Symbol.Trim().ToUpperInvariant();
        TradingPair? pair = await _marketRepository.FindPairAsync(normalizedSymbol, cancellationToken);

        if (pair is null || !pair.IsActive)
        {
            throw new DomainException(ErrorCodes.SymbolNotFound, $"找不到交易對：{normalizedSymbol}", 404);
        }

        if (!Enum.TryParse<AlertCondition>(request.Condition, ignoreCase: true, out AlertCondition condition))
        {
            throw new DomainException(ErrorCodes.ValidationError, $"無效的警報條件：{request.Condition}");
        }

        IReadOnlyList<PriceAlert> existing = await _alertRepository.GetByAccountIdAsync(accountId, cancellationToken);
        int activeCount = existing.Count(alert => !alert.IsTriggered);

        if (activeCount >= MaxActiveAlertsPerUser)
        {
            throw new DomainException(
                ErrorCodes.ValidationError,
                $"每位使用者最多同時啟用 {MaxActiveAlertsPerUser} 組價格警報");
        }

        PriceAlert alert = PriceAlert.Create(
            accountId,
            pair.Symbol,
            condition,
            pair.RoundPrice(request.TargetPrice),
            request.Note,
            _timeProvider.GetUtcNow());

        await _alertRepository.AddAsync(alert, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapAlertDto(alert);
    }

    public async Task DeleteAlertAsync(
        Guid accountId,
        Guid alertId,
        CancellationToken cancellationToken = default)
    {
        PriceAlert? alert = await _alertRepository.FindByIdAsync(alertId, cancellationToken);

        if (alert is null || alert.AccountId != accountId)
        {
            throw new DomainException(ErrorCodes.OrderNotFound, "找不到該價格警報", 404);
        }

        _alertRepository.Remove(alert);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task EvaluateAlertsAsync(
        string symbol,
        decimal latestPrice,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<PriceAlert> activeAlerts = await _alertRepository.GetActiveBySymbolAsync(symbol, cancellationToken);
        List<PriceAlert> triggered = activeAlerts.Where(alert => alert.ShouldTrigger(latestPrice)).ToList();

        if (triggered.Count == 0)
        {
            return;
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();

        foreach (PriceAlert alert in triggered)
        {
            alert.MarkTriggered(latestPrice, now);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (PriceAlert alert in triggered)
        {
            await _marketBroadcaster.NotifyPriceAlertTriggeredAsync(
                alert.AccountId,
                MapAlertDto(alert),
                cancellationToken);
        }
    }

    public static PriceAlertDto MapAlertDto(PriceAlert alert)
    {
        return new PriceAlertDto(
            alert.Id,
            alert.Symbol,
            alert.Condition.ToString(),
            alert.TargetPrice,
            alert.Note,
            alert.IsTriggered,
            alert.TriggeredPrice,
            alert.CreatedAt,
            alert.TriggeredAt);
    }
}
