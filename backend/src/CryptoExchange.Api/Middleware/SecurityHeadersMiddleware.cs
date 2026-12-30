namespace CryptoExchange.Api.Middleware;

public sealed class SecurityHeadersMiddleware
{
    private static readonly string[] DocsRoutePrefixes =
    [
        "/scalar",
        "/openapi"
    ];

    private static readonly string[] SensitiveRoutePrefixes =
    [
        "/api/v1/account",
        "/api/v1/wallets",
        "/api/v1/orders",
        "/api/v1/slots",
        "/api/v1/grid-bots",
        "/api/v1/alerts",
        "/api/v1/analytics",
        "/api/v1/realtime"
    ];

    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        PathString path = context.Request.Path;

        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        context.Response.Headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";

        if (!IsDocsRoute(path))
        {
            context.Response.Headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
        }

        if (IsSensitiveRoute(path))
        {
            context.Response.Headers["Cache-Control"] = "no-store";
            context.Response.Headers["Pragma"] = "no-cache";
        }

        await _next(context);
    }

    private static bool IsDocsRoute(PathString path)
    {
        foreach (string prefix in DocsRoutePrefixes)
        {
            if (path.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsSensitiveRoute(PathString path)
    {
        foreach (string prefix in SensitiveRoutePrefixes)
        {
            if (path.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
