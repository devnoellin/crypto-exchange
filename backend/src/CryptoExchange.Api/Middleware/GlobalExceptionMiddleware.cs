using System.Text.Json;
using Microsoft.Extensions.Logging;
using CryptoExchange.Application.Common;
using CryptoExchange.Domain.Common;

namespace CryptoExchange.Api.Middleware;

public sealed partial class GlobalExceptionMiddleware
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (DomainException ex)
        {
            await WriteErrorAsync(context, ex.HttpStatusCode, ex.Code, ex.Message);
        }
        catch (ConcurrencyConflictException ex)
        {
            await WriteErrorAsync(context, StatusCodes.Status409Conflict, ErrorCodes.ConcurrencyConflict, ex.Message);
        }
        catch (Exception ex)
        {
            LogUnhandledException(_logger, ex);
            await WriteErrorAsync(
                context,
                StatusCodes.Status500InternalServerError,
                ErrorCodes.InternalError,
                "系統發生非預期錯誤，請稍後再試");
        }
    }

    private static async Task WriteErrorAsync(
        HttpContext context,
        int statusCode,
        string code,
        string message)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";

        ApiResponse<object?> payload = ApiResponse<object?>.Fail(code, message);
        string json = JsonSerializer.Serialize(payload, SerializerOptions);

        await context.Response.WriteAsync(json);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "未預期的系統例外")]
    private static partial void LogUnhandledException(ILogger logger, Exception exception);
}
