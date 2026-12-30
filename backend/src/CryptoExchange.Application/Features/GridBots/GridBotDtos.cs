using System.ComponentModel.DataAnnotations;

namespace CryptoExchange.Application.Features.GridBots;

public sealed record CreateGridBotRequest(
    [Required, StringLength(24)] string Symbol,
    [Range(typeof(decimal), "0.00000001", "1000000000", ParseLimitsInInvariantCulture = true)] decimal LowerPrice,
    [Range(typeof(decimal), "0.00000001", "1000000000", ParseLimitsInInvariantCulture = true)] decimal UpperPrice,
    [Range(2, 100)] int GridCount,
    [Range(typeof(decimal), "1", "1000000000", ParseLimitsInInvariantCulture = true)] decimal InvestmentUsdt);

public sealed record GridBotDto(
    Guid Id,
    string Symbol,
    decimal LowerPrice,
    decimal UpperPrice,
    int GridCount,
    decimal GridStep,
    decimal InvestmentUsdt,
    string Status,
    int CompletedArbitrages,
    decimal RealizedProfitUsdt,
    decimal ProfitPercent,
    DateTimeOffset CreatedAt,
    DateTimeOffset? StoppedAt);
