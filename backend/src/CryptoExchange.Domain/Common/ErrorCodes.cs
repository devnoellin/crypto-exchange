namespace CryptoExchange.Domain.Common;

public static class ErrorCodes
{
    public const string ValidationError = "VALIDATION_ERROR";
    public const string InvalidCredentials = "INVALID_CREDENTIALS";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string AccountEmailExists = "ACCOUNT_EMAIL_EXISTS";
    public const string SymbolNotFound = "SYMBOL_NOT_FOUND";
    public const string OrderNotFound = "ORDER_NOT_FOUND";
    public const string OrderCannotCancel = "ORDER_CANNOT_CANCEL";
    public const string InsufficientBalance = "INSUFFICIENT_BALANCE";
    public const string MinOrderQuantity = "MIN_ORDER_QUANTITY";
    public const string NoLiquidity = "NO_LIQUIDITY";
    public const string ConcurrencyConflict = "CONCURRENCY_CONFLICT";
    public const string RateLimitExceeded = "RATE_LIMIT_EXCEEDED";
    public const string InternalError = "INTERNAL_ERROR";
}
