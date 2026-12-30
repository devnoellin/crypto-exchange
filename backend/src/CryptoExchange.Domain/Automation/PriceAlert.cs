using CryptoExchange.Domain.Common;

namespace CryptoExchange.Domain.Automation;

public sealed class PriceAlert : AggregateRoot
{
    public Guid AccountId { get; private set; }

    public string Symbol { get; private set; } = string.Empty;

    public AlertCondition Condition { get; private set; }

    public decimal TargetPrice { get; private set; }

    public string Note { get; private set; } = string.Empty;

    public bool IsTriggered { get; private set; }

    public decimal? TriggeredPrice { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? TriggeredAt { get; private set; }

    private PriceAlert()
    {
    }

    public static PriceAlert Create(
        Guid accountId,
        string symbol,
        AlertCondition condition,
        decimal targetPrice,
        string? note = null,
        DateTimeOffset? utcNow = null)
    {
        if (accountId == Guid.Empty)
        {
            throw new DomainException(ErrorCodes.ValidationError, "帳號 ID 不可為空");
        }

        if (targetPrice <= 0m)
        {
            throw new DomainException(ErrorCodes.ValidationError, "警報目標價格必須大於 0");
        }

        return new PriceAlert
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            Symbol = symbol.Trim().ToUpperInvariant(),
            Condition = condition,
            TargetPrice = targetPrice,
            Note = (note ?? string.Empty).Trim(),
            IsTriggered = false,
            CreatedAt = utcNow ?? DateTimeOffset.UtcNow
        };
    }

    public bool ShouldTrigger(decimal latestPrice)
    {
        if (IsTriggered || latestPrice <= 0m)
        {
            return false;
        }

        if (Condition == AlertCondition.Above)
        {
            return latestPrice >= TargetPrice;
        }

        return latestPrice <= TargetPrice;
    }

    public void MarkTriggered(decimal latestPrice, DateTimeOffset? utcNow = null)
    {
        if (IsTriggered)
        {
            return;
        }

        IsTriggered = true;
        TriggeredPrice = latestPrice;
        TriggeredAt = utcNow ?? DateTimeOffset.UtcNow;
    }
}
