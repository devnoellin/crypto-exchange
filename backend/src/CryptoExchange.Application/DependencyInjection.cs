using Microsoft.Extensions.DependencyInjection;
using CryptoExchange.Application.Features.Accounts;
using CryptoExchange.Application.Features.Alerts;
using CryptoExchange.Application.Features.Analytics;
using CryptoExchange.Application.Features.GridBots;
using CryptoExchange.Application.Features.Markets;
using CryptoExchange.Application.Features.Orders;
using CryptoExchange.Application.Features.Wallets;

namespace CryptoExchange.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AccountService>();
        services.AddScoped<MarketQueryService>();
        services.AddScoped<WalletService>();
        services.AddScoped<OrderQueryService>();
        services.AddScoped<OrderSettlementCoordinator>();
        services.AddScoped<OrderCommandService>();
        services.AddScoped<AnalyticsService>();
        services.AddScoped<GridBotService>();
        services.AddScoped<PriceAlertService>();

        return services;
    }
}
