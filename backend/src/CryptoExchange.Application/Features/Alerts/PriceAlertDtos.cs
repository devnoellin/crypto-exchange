using System.ComponentModel.DataAnnotations;

namespace CryptoExchange.Application.Features.Alerts;

public sealed record CreatePriceAlertRequest(
    [Required, StringLength(24)] string Symbol,
    [Required, StringLength(16)] string Condition,
    [Range(typeof(decimal), "0.00000001", "1000000000", ParseLimitsInInvariantCulture = true)] decimal TargetPrice,
    [StringLength(200)] string? Note);

public sealed record PriceAlertDto(
    Guid Id,
    string Symbol,
    string Condition,
    decimal TargetPrice,
    string Note,
    bool IsTriggered,
    decimal? TriggeredPrice,
    DateTimeOffset CreatedAt,
    DateTimeOffset? TriggeredAt);
