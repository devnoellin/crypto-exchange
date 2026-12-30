using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using CryptoExchange.Application.Features.Accounts;
using CryptoExchange.Application.Features.Alerts;
using CryptoExchange.Application.Features.GridBots;
using CryptoExchange.Application.Features.Markets;
using CryptoExchange.Application.Features.Orders;
using CryptoExchange.Application.Features.Wallets;
using CryptoExchange.Application.Ports;
using CryptoExchange.Infrastructure.Background;
using CryptoExchange.Infrastructure.Matching;
using CryptoExchange.Infrastructure.Persistence;
using CryptoExchange.Infrastructure.Persistence.Repositories;
using CryptoExchange.Infrastructure.Security;
using CryptoExchange.Infrastructure.Seeding;

namespace CryptoExchange.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddPersistence(configuration);
        services.AddSecurityServices(configuration);
        services.AddRepositories();
        services.AddBackgroundServices(configuration);

        return services;
    }

    private static void AddPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string? configuredConnection = configuration.GetConnectionString("DefaultConnection");
        string connectionString = !string.IsNullOrWhiteSpace(configuredConnection)
            ? configuredConnection
            : "Host=localhost;Port=5432;Database=crypto_exchange;Username=crypto;Password=crypto_dev_pwd";

        services.AddDbContextPool<ExchangeDbContext>(options =>
            options.UseNpgsql(connectionString)
                .ConfigureWarnings(warnings =>
                    warnings.Ignore(RelationalEventId.PendingModelChangesWarning)));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IDatabaseHealthChecker, DatabaseHealthChecker>();
        services.AddScoped<DatabaseInitializer>();
    }

    private static void AddSecurityServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        IConfigurationSection jwtSection = configuration.GetSection(JwtSettings.SectionName);

        services.Configure<JwtSettings>(options =>
        {
            if (!string.IsNullOrWhiteSpace(jwtSection["SecretKey"]))
            {
                options.SecretKey = jwtSection["SecretKey"]!;
            }

            if (!string.IsNullOrWhiteSpace(jwtSection["Issuer"]))
            {
                options.Issuer = jwtSection["Issuer"]!;
            }

            if (!string.IsNullOrWhiteSpace(jwtSection["Audience"]))
            {
                options.Audience = jwtSection["Audience"]!;
            }

            if (int.TryParse(jwtSection["ExpirationHours"], out int hours) && hours > 0)
            {
                options.ExpirationHours = hours;
            }
        });

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IOrderBookEngine, InMemoryOrderBookEngine>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
    }

    private static void AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IWalletRepository, WalletRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IMarketRepository, MarketRepository>();
        services.AddScoped<IGridBotRepository, GridBotRepository>();
        services.AddScoped<IPriceAlertRepository, PriceAlertRepository>();
    }

    private static void AddBackgroundServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string? enableMakerRaw = configuration["Simulation:EnableMarketMaker"];
        bool isMarketMakerEnabled = !string.Equals(enableMakerRaw, "false", StringComparison.OrdinalIgnoreCase);

        if (isMarketMakerEnabled)
        {
            services.AddHostedService<MarketMakerHostedService>();
            services.AddHostedService<SystemDataRetentionHostedService>();
        }
    }
}
