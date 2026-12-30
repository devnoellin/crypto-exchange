using System.IO.Compression;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.Logging;
using Scalar.AspNetCore;
using CryptoExchange.Api.Hubs;
using CryptoExchange.Api.Middleware;
using CryptoExchange.Application.Common;
using CryptoExchange.Domain.Common;
using CryptoExchange.Infrastructure.Seeding;

namespace CryptoExchange.Api.Extensions;

public static partial class ApiPipelineExtensions
{
    private const string CorsPolicyName = "ExchangeClient";
    private const string PublicMarketsCachePolicy = "PublicMarkets";
    private const int DatabaseInitMaxAttempts = 10;
    private const long MaxRequestBodyBytes = 1_048_576;

    private static readonly string[] DefaultAllowedOrigins =
    [
        "http://localhost:5173",
        "http://localhost:8080",
        "http://localhost:3000"
    ];

    private static readonly string[] AllowedCorsMethods =
    [
        "GET",
        "POST",
        "PUT",
        "PATCH",
        "DELETE",
        "OPTIONS"
    ];

    private static readonly string[] AllowedCorsHeaders =
    [
        "Authorization",
        "Content-Type",
        "X-Idempotency-Key",
        "X-Correlation-Id",
        "X-Requested-With",
        "X-SignalR-User-Agent"
    ];

    public static ConfigureWebHostBuilder ConfigureExchangeKestrel(this ConfigureWebHostBuilder webHost)
    {
        webHost.ConfigureKestrel(options =>
        {
            options.AddServerHeader = false;
            options.Limits.MaxRequestBodySize = MaxRequestBodyBytes;
        });

        return webHost;
    }

    public static IServiceCollection AddExchangeApiPlatform(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddControllers()
            .ConfigureApiBehaviorOptions(options =>
            {
                options.InvalidModelStateResponseFactory = BuildValidationErrorResponse;
            });
        services.AddSignalR();
        services.AddOpenApi();
        services.AddExchangeResponseCompression();
        services.AddExchangeOutputCache();
        services.AddExchangeCors(configuration);

        return services;
    }

    public static IServiceCollection AddExchangeCors(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string[] allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? DefaultAllowedOrigins;

        services.AddCors(options =>
        {
            options.AddPolicy(CorsPolicyName, policy =>
            {
                policy.WithOrigins(allowedOrigins)
                    .WithMethods(AllowedCorsMethods)
                    .WithHeaders(AllowedCorsHeaders)
                    .WithExposedHeaders(CorrelationIdMiddleware.HeaderName)
                    .AllowCredentials();
            });
        });

        return services;
    }

    public static WebApplication UseExchangePipeline(this WebApplication app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();

        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
        }

        app.UseMiddleware<SecurityHeadersMiddleware>();
        app.UseMiddleware<GlobalExceptionMiddleware>();
        app.UseResponseCompression();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference(options =>
            {
                options.Title = "VERTEX Spot Exchange API";
                options.Theme = ScalarTheme.DeepSpace;
            });
        }

        app.UseCors(CorsPolicyName);
        app.UseOutputCache();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();

        app.MapControllers();
        app.MapHub<MarketHub>("/hubs/market");

        return app;
    }

    public static async Task InitializeExchangeDatabaseAsync(this WebApplication app)
    {
        if (app.Environment.IsEnvironment("Testing"))
        {
            return;
        }

        // 啟動時套用 EF Core Migrations 並初始化交易對與歷史 K 線；預設開發帳號僅限 Development 或顯式環境變數啟用
        bool shouldSeedDevAccounts = app.Environment.IsDevelopment()
            || string.Equals(app.Configuration["SEED_DEV_ACCOUNTS"], "true", StringComparison.OrdinalIgnoreCase);

        for (int attempt = 1; attempt <= DatabaseInitMaxAttempts; attempt++)
        {
            try
            {
                using IServiceScope scope = app.Services.CreateScope();
                DatabaseInitializer initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();

                await initializer.InitializeAsync(shouldSeedDevAccounts);

                return;
            }
            catch (Exception ex) when (attempt < DatabaseInitMaxAttempts)
            {
                LogDatabaseNotReadyRetry(app.Logger, attempt, DatabaseInitMaxAttempts, ex);
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }
    }

    private static void AddExchangeResponseCompression(this IServiceCollection services)
    {
        services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
            options.Providers.Add<BrotliCompressionProvider>();
            options.Providers.Add<GzipCompressionProvider>();
        });
        services.Configure<BrotliCompressionProviderOptions>(options =>
        {
            options.Level = CompressionLevel.Fastest;
        });
        services.Configure<GzipCompressionProviderOptions>(options =>
        {
            options.Level = CompressionLevel.Fastest;
        });
    }

    private static void AddExchangeOutputCache(this IServiceCollection services)
    {
        services.AddOutputCache(options =>
        {
            options.AddPolicy(PublicMarketsCachePolicy, policy => policy
                .Expire(TimeSpan.FromSeconds(5))
                .Tag("markets"));
        });
    }

    private static IActionResult BuildValidationErrorResponse(ActionContext context)
    {
        string message = context.ModelState.Values
            .SelectMany(entry => entry.Errors)
            .Select(error => error.ErrorMessage)
            .FirstOrDefault(errorMessage => !string.IsNullOrWhiteSpace(errorMessage))
            ?? "請求參數格式不正確";

        return new BadRequestObjectResult(ApiResponse<object?>.Fail(ErrorCodes.ValidationError, message));
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "資料庫尚未就緒（第 {Attempt}/{MaxAttempts} 次），2 秒後重試...")]
    private static partial void LogDatabaseNotReadyRetry(ILogger logger, int attempt, int maxAttempts, Exception exception);
}
