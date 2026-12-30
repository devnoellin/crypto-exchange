using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;

namespace CryptoExchange.Api.Hubs;

public sealed class MarketHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        string? accountId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!string.IsNullOrWhiteSpace(accountId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, GetAccountGroupName(accountId));
        }

        await base.OnConnectedAsync();
    }

    public Task SubscribeSymbol(string symbol)
    {
        string normalized = symbol.Trim().ToUpperInvariant();

        return Groups.AddToGroupAsync(Context.ConnectionId, GetSymbolGroupName(normalized));
    }

    public Task UnsubscribeSymbol(string symbol)
    {
        string normalized = symbol.Trim().ToUpperInvariant();

        return Groups.RemoveFromGroupAsync(Context.ConnectionId, GetSymbolGroupName(normalized));
    }

    public static string GetSymbolGroupName(string symbol)
    {
        return $"symbol:{symbol.Trim().ToUpperInvariant()}";
    }

    public static string GetAccountGroupName(string accountId)
    {
        return $"account:{accountId}";
    }
}
