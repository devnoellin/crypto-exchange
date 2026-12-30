namespace CryptoExchange.Domain.Common;

public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}
