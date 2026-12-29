namespace webTraCuuSanPhamAnToan.Models.Api;

public sealed class ApiResponse<T>
{
    public bool Success { get; init; }
    public string Message { get; init; } = "";
    public T? Data { get; init; }
    public string? ErrorCode { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;

    public static ApiResponse<T> Ok(T data, string message = "Thành công.") => new()
    {
        Success = true,
        Message = message,
        Data = data,
        Timestamp = DateTime.UtcNow
    };

    public static ApiResponse<T> Fail(string message, string errorCode, T? data = default) => new()
    {
        Success = false,
        Message = message,
        ErrorCode = errorCode,
        Data = data,
        Timestamp = DateTime.UtcNow
    };
}

public sealed class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages { get; init; }
}
