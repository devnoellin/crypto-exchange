using CryptoExchange.Api.Extensions;
using CryptoExchange.Api.Services;
using CryptoExchange.Application;
using CryptoExchange.Application.Ports;
using CryptoExchange.Infrastructure;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureExchangeKestrel();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSingleton<IMarketBroadcaster, SignalRMarketBroadcaster>();
builder.Services.AddExchangeApiPlatform(builder.Configuration);
builder.Services.AddExchangeRateLimiting();
builder.Services.AddExchangeAuthentication(builder.Configuration, builder.Environment);

WebApplication app = builder.Build();

await app.InitializeExchangeDatabaseAsync();
app.UseExchangePipeline();

app.Run();

public partial class Program;
