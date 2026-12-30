namespace CryptoExchange.Application.Common;

/// <summary>
/// 代表 EF Core 樂觀鎖（Version Concurrency Token）或資料庫鎖定衝突，
/// 由 Application 層進行安全重試或轉回 HTTP 409 CONCURRENCY_CONFLICT。
/// </summary>
public sealed class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
