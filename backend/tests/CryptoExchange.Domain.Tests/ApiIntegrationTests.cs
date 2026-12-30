using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using CryptoExchange.Application.Common;
using CryptoExchange.Application.Features.Accounts;
using CryptoExchange.Application.Features.Markets;
using CryptoExchange.Application.Features.Wallets;
using CryptoExchange.Domain.Common;
using Xunit;

namespace CryptoExchange.Domain.Tests;

public sealed class ApiIntegrationTests : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ExchangeApiFactory _factory;
    private readonly HttpClient _client;

    public ApiIntegrationTests()
    {
        _factory = new ExchangeApiFactory();
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task GetTickers_ShouldReturnOkWithSecurityHeadersAndCorrelationId()
    {
        HttpResponseMessage response = await _client.GetAsync("/api/v1/markets/tickers");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertSecurityHeaders(response);
        Assert.True(response.Headers.TryGetValues("X-Correlation-Id", out IEnumerable<string>? correlationValues));
        Assert.NotNull(correlationValues);
        Assert.False(string.IsNullOrWhiteSpace(correlationValues.FirstOrDefault()));

        ApiResponse<List<TickerDto>>? envelope = await response.Content.ReadFromJsonAsync<ApiResponse<List<TickerDto>>>(JsonOptions);

        Assert.NotNull(envelope);
        Assert.True(envelope.Success);
        Assert.NotNull(envelope.Data);
        Assert.Contains(envelope.Data, ticker => ticker.Symbol == "BTC_USDT");
    }

    [Fact]
    public async Task Request_WithCustomCorrelationId_ShouldEchoCorrelationIdHeader()
    {
        const string expectedCorrelationId = "trace-exchange-2026_01";
        using HttpRequestMessage request = new(HttpMethod.Get, "/api/v1/markets/tickers");

        request.Headers.Add("X-Correlation-Id", expectedCorrelationId);

        HttpResponseMessage response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TryGetValues("X-Correlation-Id", out IEnumerable<string>? correlationValues));
        Assert.Contains(expectedCorrelationId, correlationValues);
    }

    [Fact]
    public async Task GetWalletBalances_WithoutJwt_ShouldReturnUnauthorizedWithNoStoreHeaders()
    {
        HttpResponseMessage response = await _client.GetAsync("/api/v1/wallets/balances");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        AssertSecurityHeaders(response);
        AssertNoStoreCacheHeaders(response);
    }

    [Fact]
    public async Task RegisterAndDeposit_ShouldReturnAuthenticatedBalancesAndUpdatedDeposit()
    {
        AccountSessionDto session = await RegisterAndAuthorizeAsync("alice@cryptoexchange.test", "StrongPass123!", "Alice");

        Assert.False(string.IsNullOrWhiteSpace(session.AccessToken));

        HttpResponseMessage balancesResponse = await _client.GetAsync("/api/v1/wallets/balances");

        Assert.Equal(HttpStatusCode.OK, balancesResponse.StatusCode);
        AssertNoStoreCacheHeaders(balancesResponse);

        ApiResponse<List<WalletBalanceDto>>? balancesEnvelope =
            await balancesResponse.Content.ReadFromJsonAsync<ApiResponse<List<WalletBalanceDto>>>(JsonOptions);

        Assert.NotNull(balancesEnvelope);
        Assert.True(balancesEnvelope.Success);
        Assert.NotNull(balancesEnvelope.Data);
        Assert.Contains(balancesEnvelope.Data, balance => balance.Asset == "USDT" && balance.Available == 100_000m);

        HttpResponseMessage depositResponse = await _client.PostAsJsonAsync(
            "/api/v1/wallets/deposit",
            new DepositRequest("USDT", 5_000m));

        Assert.Equal(HttpStatusCode.OK, depositResponse.StatusCode);

        ApiResponse<WalletBalanceDto>? depositEnvelope =
            await depositResponse.Content.ReadFromJsonAsync<ApiResponse<WalletBalanceDto>>(JsonOptions);

        Assert.NotNull(depositEnvelope);
        Assert.True(depositEnvelope.Success);
        Assert.NotNull(depositEnvelope.Data);
        Assert.Equal("USDT", depositEnvelope.Data.Asset);
        Assert.Equal(105_000m, depositEnvelope.Data.Available);
    }

    [Fact]
    public async Task Deposit_WithUnsupportedAsset_ShouldReturnStandardizedApiErrorEnvelope()
    {
        await RegisterAndAuthorizeAsync("bob@cryptoexchange.test", "StrongPass123!", "Bob");

        HttpResponseMessage response = await _client.PostAsJsonAsync(
            "/api/v1/wallets/deposit",
            new DepositRequest("INVALID_COIN", 100m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertSecurityHeaders(response);

        ApiResponse<object?>? envelope = await response.Content.ReadFromJsonAsync<ApiResponse<object?>>(JsonOptions);

        Assert.NotNull(envelope);
        Assert.False(envelope.Success);
        Assert.NotNull(envelope.Error);
        Assert.Equal(ErrorCodes.ValidationError, envelope.Error.Code);
        Assert.False(string.IsNullOrWhiteSpace(envelope.Error.Message));
    }

    [Fact]
    public async Task Register_WithInvalidModelPayload_ShouldReturnUnifiedValidationErrorEnvelope()
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync(
            "/api/v1/account/register",
            new RegisterAccountRequest("not-an-email", "123", ""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertSecurityHeaders(response);
        AssertNoStoreCacheHeaders(response);

        ApiResponse<object?>? envelope = await response.Content.ReadFromJsonAsync<ApiResponse<object?>>(JsonOptions);

        Assert.NotNull(envelope);
        Assert.False(envelope.Success);
        Assert.NotNull(envelope.Error);
        Assert.Equal(ErrorCodes.ValidationError, envelope.Error.Code);
        Assert.False(string.IsNullOrWhiteSpace(envelope.Error.Message));
    }

    [Fact]
    public async Task RegisterAndLogin_ShouldSetHttpOnlyRefreshCookieAndReportSessionStatus()
    {
        using HttpClient cookieClient = CreateManualCookieClient();

        Assert.False(await FetchSessionStatusAsync(cookieClient, null));

        HttpResponseMessage registerResponse = await cookieClient.PostAsJsonAsync(
            "/api/v1/account/register",
            new RegisterAccountRequest("cookie-user@cryptoexchange.test", "StrongPass123!", "CookieUser"));

        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);

        string registerBody = await registerResponse.Content.ReadAsStringAsync();
        string registeredToken = ExtractRefreshCookieValue(registerResponse, out string registerSetCookie);

        AssertRefreshCookieAttributes(registerSetCookie);
        Assert.DoesNotContain(registeredToken, registerBody, StringComparison.Ordinal);
        Assert.True(await FetchSessionStatusAsync(cookieClient, registeredToken));

        HttpResponseMessage loginResponse = await cookieClient.PostAsJsonAsync(
            "/api/v1/account/login",
            new LoginAccountRequest("cookie-user@cryptoexchange.test", "StrongPass123!"));

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        string loginToken = ExtractRefreshCookieValue(loginResponse, out string loginSetCookie);

        AssertRefreshCookieAttributes(loginSetCookie);
        Assert.NotEqual(registeredToken, loginToken);
    }

    [Fact]
    public async Task Refresh_ShouldRotateTokenAndRejectReplayedOrMissingCookie()
    {
        using HttpClient cookieClient = CreateManualCookieClient();

        HttpResponseMessage missingResponse = await cookieClient.PostAsync("/api/v1/account/refresh", null);

        Assert.Equal(HttpStatusCode.Unauthorized, missingResponse.StatusCode);
        AssertClearedRefreshCookie(missingResponse);

        HttpResponseMessage registerResponse = await cookieClient.PostAsJsonAsync(
            "/api/v1/account/register",
            new RegisterAccountRequest("rotate-user@cryptoexchange.test", "StrongPass123!", "RotateUser"));
        string initialToken = ExtractRefreshCookieValue(registerResponse, out _);

        using HttpRequestMessage refreshRequest = CreateRefreshRequest(initialToken);
        HttpResponseMessage refreshResponse = await cookieClient.SendAsync(refreshRequest);

        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);

        ApiResponse<AccountSessionDto>? refreshedEnvelope =
            await refreshResponse.Content.ReadFromJsonAsync<ApiResponse<AccountSessionDto>>(JsonOptions);

        Assert.NotNull(refreshedEnvelope?.Data);
        Assert.False(string.IsNullOrWhiteSpace(refreshedEnvelope.Data.AccessToken));

        string rotatedToken = ExtractRefreshCookieValue(refreshResponse, out string rotatedSetCookie);

        AssertRefreshCookieAttributes(rotatedSetCookie);
        Assert.NotEqual(initialToken, rotatedToken);

        using HttpRequestMessage replayRequest = CreateRefreshRequest(initialToken);
        HttpResponseMessage replayResponse = await cookieClient.SendAsync(replayRequest);

        Assert.Equal(HttpStatusCode.Unauthorized, replayResponse.StatusCode);
        AssertClearedRefreshCookie(replayResponse);

        ApiResponse<object?>? replayEnvelope =
            await replayResponse.Content.ReadFromJsonAsync<ApiResponse<object?>>(JsonOptions);

        Assert.NotNull(replayEnvelope?.Error);
        Assert.Equal(ErrorCodes.Unauthorized, replayEnvelope.Error.Code);
    }

    [Fact]
    public async Task Logout_ShouldRevokeRefreshTokenAndClearCookie()
    {
        using HttpClient cookieClient = CreateManualCookieClient();

        HttpResponseMessage registerResponse = await cookieClient.PostAsJsonAsync(
            "/api/v1/account/register",
            new RegisterAccountRequest("logout-user@cryptoexchange.test", "StrongPass123!", "LogoutUser"));
        string refreshToken = ExtractRefreshCookieValue(registerResponse, out _);

        using HttpRequestMessage logoutRequest = new(HttpMethod.Post, "/api/v1/account/logout");

        logoutRequest.Headers.Add("Cookie", $"vx_rt={refreshToken}");

        HttpResponseMessage logoutResponse = await cookieClient.SendAsync(logoutRequest);

        Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);
        AssertClearedRefreshCookie(logoutResponse);

        ApiResponse<bool>? logoutEnvelope =
            await logoutResponse.Content.ReadFromJsonAsync<ApiResponse<bool>>(JsonOptions);

        Assert.NotNull(logoutEnvelope);
        Assert.True(logoutEnvelope.Success);
        Assert.True(logoutEnvelope.Data);

        using HttpRequestMessage postLogoutRefresh = CreateRefreshRequest(refreshToken);
        HttpResponseMessage postLogoutResponse = await cookieClient.SendAsync(postLogoutRefresh);

        Assert.Equal(HttpStatusCode.Unauthorized, postLogoutResponse.StatusCode);
        AssertClearedRefreshCookie(postLogoutResponse);
    }

    private async Task<AccountSessionDto> RegisterAndAuthorizeAsync(string email, string password, string nickname)
    {
        HttpResponseMessage registerResponse = await _client.PostAsJsonAsync(
            "/api/v1/account/register",
            new RegisterAccountRequest(email, password, nickname));

        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);

        ApiResponse<AccountSessionDto>? envelope =
            await registerResponse.Content.ReadFromJsonAsync<ApiResponse<AccountSessionDto>>(JsonOptions);

        Assert.NotNull(envelope);
        Assert.True(envelope.Success);
        Assert.NotNull(envelope.Data);

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", envelope.Data.AccessToken);

        return envelope.Data;
    }

    private HttpClient CreateManualCookieClient()
    {
        return _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });
    }

    private static async Task<bool> FetchSessionStatusAsync(HttpClient client, string? refreshToken)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, "/api/v1/account/session-status");

        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            request.Headers.Add("Cookie", $"vx_rt={refreshToken}");
        }

        HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        ApiResponse<SessionStatusDto>? envelope =
            await response.Content.ReadFromJsonAsync<ApiResponse<SessionStatusDto>>(JsonOptions);

        Assert.NotNull(envelope?.Data);

        return envelope.Data.HasSession;
    }

    private static HttpRequestMessage CreateRefreshRequest(string refreshToken)
    {
        HttpRequestMessage request = new(HttpMethod.Post, "/api/v1/account/refresh");

        request.Headers.Add("Cookie", $"vx_rt={refreshToken}");

        return request;
    }

    private static string ExtractRefreshCookieValue(HttpResponseMessage response, out string setCookieHeader)
    {
        Assert.True(response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? cookieHeaders));
        Assert.NotNull(cookieHeaders);

        string? matched = cookieHeaders.FirstOrDefault(
            header => header.StartsWith("vx_rt=", StringComparison.OrdinalIgnoreCase));

        Assert.NotNull(matched);
        setCookieHeader = matched;

        int endIndex = matched.IndexOf(';', StringComparison.Ordinal);
        string rawValue = endIndex > 0
            ? matched["vx_rt=".Length..endIndex]
            : matched["vx_rt=".Length..];

        Assert.False(string.IsNullOrWhiteSpace(rawValue));

        return rawValue;
    }

    private static void AssertRefreshCookieAttributes(string setCookieHeader)
    {
        Assert.Contains("httponly", setCookieHeader, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", setCookieHeader, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/v1/account", setCookieHeader, StringComparison.OrdinalIgnoreCase);
    }

    private static void AssertClearedRefreshCookie(HttpResponseMessage response)
    {
        Assert.True(response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? cookieHeaders));
        Assert.NotNull(cookieHeaders);

        string? matched = cookieHeaders.FirstOrDefault(
            header => header.StartsWith("vx_rt=", StringComparison.OrdinalIgnoreCase));

        Assert.NotNull(matched);
        Assert.Contains("vx_rt=;", matched, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("expires=Thu, 01 Jan 1970", matched, StringComparison.OrdinalIgnoreCase);
        AssertRefreshCookieAttributes(matched);
    }

    private static void AssertSecurityHeaders(HttpResponseMessage response)
    {
        Assert.True(response.Headers.TryGetValues("X-Content-Type-Options", out IEnumerable<string>? contentTypeOptions));
        Assert.Contains("nosniff", contentTypeOptions);

        Assert.True(response.Headers.TryGetValues("X-Frame-Options", out IEnumerable<string>? frameOptions));
        Assert.Contains("DENY", frameOptions);

        Assert.True(response.Headers.TryGetValues("Referrer-Policy", out IEnumerable<string>? referrerPolicy));
        Assert.Contains("strict-origin-when-cross-origin", referrerPolicy);

        Assert.True(response.Headers.TryGetValues("Permissions-Policy", out IEnumerable<string>? permissionsPolicy));
        Assert.Contains("geolocation=(), microphone=(), camera=()", permissionsPolicy);

        Assert.True(response.Headers.TryGetValues("Content-Security-Policy", out IEnumerable<string>? cspValues));
        Assert.Contains("default-src 'none'; frame-ancestors 'none'", cspValues);
    }

    private static void AssertNoStoreCacheHeaders(HttpResponseMessage response)
    {
        Assert.NotNull(response.Headers.CacheControl);
        Assert.True(response.Headers.CacheControl.NoStore);
        Assert.True(response.Headers.TryGetValues("Pragma", out IEnumerable<string>? pragmaValues));
        Assert.Contains("no-cache", pragmaValues);
    }
}
