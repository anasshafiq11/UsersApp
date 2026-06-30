namespace Users.API.Models.DTOs.Response;

/// <summary>
/// Generic API response wrapper used for all endpoints.
/// </summary>
public class ApiResponse<T>
{
    public bool Success { get; private set; }
    public string Message { get; private set; }
    public T? Data { get; private set; }
    public List<string>? Errors { get; private set; }
    public int StatusCode { get; private set; }
    public DateTime Timestamp { get; private set; } = DateTime.UtcNow;

    public ApiResponse() { }
    private ApiResponse(bool success, string message, T? data, List<string>? errors, int statusCode)
    {
        Success = success;
        Message = message;
        Data = data;
        Errors = errors;
        StatusCode = statusCode;
    }

    //  Factory helpers 

    public static ApiResponse<T> Ok(T data, string message = "Operation completed successfully.")
        => new(true, message, data, null, 200);

    public static ApiResponse<T> Created(T data, string message = "Resource created successfully.")
        => new(true, message, data, null, 201);

    public static ApiResponse<T> NoContent(string message = "No content.")
        => new(true, message, default, null, 204);

    public static ApiResponse<T> BadRequest(string message, List<string>? errors = null)
        => new(false, message, default, errors, 400);

    public static ApiResponse<T> Unauthorized(string message = "Unauthorized. Please authenticate.")
        => new(false, message, default, null, 401);

    public static ApiResponse<T> Forbidden(string message = "You do not have permission to perform this action.")
        => new(false, message, default, null, 403);

    public static ApiResponse<T> NotFound(string message = "Resource not found.")
        => new(false, message, default, null, 404);

    public static ApiResponse<T> Conflict(string message)
        => new(false, message, default, null, 409);

    public static ApiResponse<T> InternalError(string message = "An unexpected error occurred. Please try again later.")
        => new(false, message, default, null, 500);

    public static ApiResponse<T> ValidationFailed(List<string> errors)
        => new(false, "Validation failed.", default, errors, 422);
}


public class ApiResponse : ApiResponse<object?>
{
    private ApiResponse(bool success, string message, object? data, List<string>? errors, int statusCode)
        : base() { }

    public static new ApiResponse<object?> Ok(string message = "Operation completed successfully.")
        => ApiResponse<object?>.Ok(null, message);

    public static new ApiResponse<object?> NoContent(string message = "No content.")
        => ApiResponse<object?>.NoContent(message);

    public static new ApiResponse<object?> BadRequest(string message, List<string>? errors = null)
        => ApiResponse<object?>.BadRequest(message, errors);

    public static new ApiResponse<object?> NotFound(string message = "Resource not found.")
        => ApiResponse<object?>.NotFound(message);

    public static new ApiResponse<object?> Unauthorized(string message = "Unauthorized. Please authenticate.")
        => ApiResponse<object?>.Unauthorized(message);

    public static new ApiResponse<object?> Forbidden(string message = "You do not have permission to perform this action.")
        => ApiResponse<object?>.Forbidden(message);

    public static new ApiResponse<object?> InternalError(string message = "An unexpected error occurred.")
        => ApiResponse<object?>.InternalError(message);

    public static new ApiResponse<object?> Conflict(string message)
        => ApiResponse<object?>.Conflict(message);

}
