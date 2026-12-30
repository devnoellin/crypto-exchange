using System.ComponentModel.DataAnnotations;

namespace CryptoExchange.Application.Features.Orders;

public sealed record PlaceOrderRequest(
    [Required, StringLength(24)] string Symbol,
    [Required, StringLength(16)] string Side,
    [Required, StringLength(16)] string Type,
    [Range(typeof(decimal), "0.00000001", "1000000000", ParseLimitsInInvariantCulture = true)] decimal? Price,
    [Range(typeof(decimal), "0.00000001", "1000000000", ParseLimitsInInvariantCulture = true)] decimal? StopPrice,
    [Range(typeof(decimal), "0.00000001", "1000000000", ParseLimitsInInvariantCulture = true)] decimal Quantity,
    [StringLength(64)] string? ClientOrderId);

public sealed record OrderDto(
    Guid Id,
    string? ClientOrderId,
    string Symbol,
    string Side,
    string Type,
    decimal Price,
    decimal? StopPrice,
    string TriggerDirection,
    decimal Quantity,
    decimal FilledQuantity,
    decimal RemainingQuantity,
    decimal AveragePrice,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record UserTradeDto(
    Guid Id,
    Guid OrderId,
    string Symbol,
    string Side,
    decimal Price,
    decimal Quantity,
    decimal QuoteTotal,
    decimal Fee,
    string FeeAsset,
    DateTimeOffset ExecutedAt);
