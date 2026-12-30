using System.Security.Claims;
using System.Text.Json;
using System.Threading.RateLimiting;
using CryptoExchange.Application.Common;
using CryptoExchange.Domain.Common;

namespace CryptoExchange.Api.Extensions;

public static class RateLimitingExtensions
{
    private static readonly JsonSerializerOptions CamelCaseJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static IServiceCollection AddExchangeRateLimiting(this IServiceCollection services)
    {
        // .NET 10 原生 API 限流（防止登入暴力破解、下單與儲值入金 API 遭狂刷）
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = WriteRateLimitRejectedResponseAsync;

            options.AddPolicy("account", httpContext => CreateFixedWindowPartition(
                "account",
                ResolveClientIpKey(httpContext),
                permitLimit: 20));

            options.AddPolicy("order", httpContext => CreateFixedWindowPartition(
                "order",
                ResolveAccountOrIpKey(httpContext),
                permitLimit: 60));

            options.AddPolicy("deposit", httpContext => CreateFixedWindowPartition(
                "deposit",
                ResolveAccountOrIpKey(httpContext),
                permitLimit: 15));
        });

        return services;
    }

    private static async ValueTask WriteRateLimitRejectedResponseAsync(
        Microsoft.AspNetCore.RateLimiting.OnRejectedContext context,
        CancellationToken cancellationToken)
    {
        context.HttpContext.Response.ContentType = "application/json; charset=utf-8";

        ApiResponse<object?> payload = ApiResponse<object?>.Fail(
            ErrorCodes.RateLimitExceeded,
            "請求過於頻繁，請稍後再試");
        string json = JsonSerializer.Serialize(payload, CamelCaseJsonOptions);

        await context.HttpContext.Response.WriteAsync(json, cancellationToken);
    }

    private static RateLimitPartition<string> CreateFixedWindowPartition(
        string policyName,
        string key,
        int permitLimit)
    {
        return RateLimitPartition.GetFixedWindowLimiter(
            $"{policyName}:{key}",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
    }

    private static string ResolveClientIpKey(HttpContext httpContext)
    {
        return httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous";
    }

    private static string ResolveAccountOrIpKey(HttpContext httpContext)
    {
        return httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? ResolveClientIpKey(httpContext);
    }
}
