namespace CryptoExchange.Application.Common;

public sealed record ApiError(string Code, string Message);

public sealed record ApiResponse<T>(bool Success, T? Data, ApiError? Error)
{
    public static ApiResponse<T> Ok(T data)
    {
        return new ApiResponse<T>(true, data, null);
    }

    public static ApiResponse<T> Fail(string code, string message)
    {
        return new ApiResponse<T>(false, default, new ApiError(code, message));
    }
}
