using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using CryptoExchange.Infrastructure.Security;

namespace CryptoExchange.Api.Extensions;

public static class AuthenticationExtensions
{
    private const int MinimumSecretByteLength = 32;
    private const int TokenClockSkewSeconds = 10;

    public static IServiceCollection AddExchangeAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        JwtSettings jwtSettings = ResolveAndValidateJwtSettings(configuration, environment);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidAudience = jwtSettings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
                    ClockSkew = TimeSpan.FromSeconds(TokenClockSkewSeconds)
                };

                // 允許 SignalR WebSocket 透過 query string 傳遞 access_token
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = HandleSignalRTokenMessageReceived
                };
            });

        services.AddAuthorization();

        return services;
    }

    private static JwtSettings ResolveAndValidateJwtSettings(
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        JwtSettings jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
            ?? new JwtSettings();
        string defaultDevSecret = new JwtSettings().SecretKey;

        if (!environment.IsDevelopment())
        {
            bool isInvalidSecret = string.IsNullOrWhiteSpace(jwtSettings.SecretKey)
                || jwtSettings.SecretKey == defaultDevSecret
                || jwtSettings.SecretKey.StartsWith("CHANGE_ME", StringComparison.OrdinalIgnoreCase)
                || Encoding.UTF8.GetByteCount(jwtSettings.SecretKey) < MinimumSecretByteLength;

            if (isInvalidSecret)
            {
                throw new InvalidOperationException(
                    "正式環境啟動失敗：必須透過環境變數 Jwt__SecretKey 提供至少 32 位元組的專屬簽章密鑰（禁止使用預設開發金鑰或 CHANGE_ME 占位符）。");
            }
        }

        if (string.IsNullOrWhiteSpace(jwtSettings.SecretKey))
        {
            jwtSettings.SecretKey = defaultDevSecret;
        }

        return jwtSettings;
    }

    private static Task HandleSignalRTokenMessageReceived(MessageReceivedContext context)
    {
        string? accessToken = context.Request.Query["access_token"];
        PathString path = context.HttpContext.Request.Path;

        if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
        {
            context.Token = accessToken;
        }

        return Task.CompletedTask;
    }
}
