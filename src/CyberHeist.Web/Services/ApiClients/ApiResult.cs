namespace CyberHeist.Web.Services.ApiClients;

public sealed record ApiResult(
    bool IsSuccess,
    int StatusCode,
    string? ErrorMessage = null)
{
    public static ApiResult Success(int statusCode = 200) => new(true, statusCode);

    public static ApiResult Failure(int statusCode, string errorMessage) => new(false, statusCode, errorMessage);
}

public sealed record ApiResult<T>(
    bool IsSuccess,
    int StatusCode,
    T? Data = default,
    string? ErrorMessage = null)
{
    public static ApiResult<T> Success(T data, int statusCode = 200) => new(true, statusCode, data);

    public static ApiResult<T> Failure(int statusCode, string errorMessage) => new(false, statusCode, default, errorMessage);
}
