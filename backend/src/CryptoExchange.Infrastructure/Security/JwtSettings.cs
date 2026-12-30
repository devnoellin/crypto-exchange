namespace CryptoExchange.Infrastructure.Security;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    public string SecretKey { get; set; } = "crypto-exchange-Super-Secret-Exchange-Signing-Key-2026-AtLeast32Bytes!";

    public string Issuer { get; set; } = "CryptoExchange.Api";

    public string Audience { get; set; } = "CryptoExchange.Client";

    public int ExpirationHours { get; set; } = 24;
}
