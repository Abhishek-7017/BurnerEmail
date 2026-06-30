namespace BurnerEmail.Api.DTOs.Responses;

/// <summary>
/// Unified API response envelope.
/// Every endpoint returns this shape — clients always know what to expect.
///
/// Success:  { "data": {...}, "meta": null,  "error": null }
/// Failure:  { "data": null,  "meta": null,  "error": {...} }
/// </summary>
public sealed class ApiResponse<T>
{
    public T? Data { get; init; }
    public ApiError? Error { get; init; }
    public ApiMeta? Meta { get; init; }

    public static ApiResponse<T> Ok(T data, ApiMeta? meta = null) =>
        new() { Data = data, Meta = meta };

    public static ApiResponse<T> Fail(ApiError error) =>
        new() { Error = error };
}

// Non-generic convenience (for 204-style responses that still return a body)
public static class ApiResponse
{
    public static ApiResponse<T> Ok<T>(T data, ApiMeta? meta = null) =>
        ApiResponse<T>.Ok(data, meta);

    public static ApiResponse<object> NoContent() =>
        ApiResponse<object>.Ok(new { });
}

public sealed record ApiError(
    string Code,
    string Message,
    IReadOnlyList<FieldError>? Fields = null
);

public sealed record FieldError(string Field, string Message);

public sealed record ApiMeta(
    int? Page = null,
    int? PageSize = null,
    int? TotalCount = null,
    int? TotalPages = null
);