using System.Net;
using System.Text.Json;
using Users.API.Models.DTOs.Response;

namespace Users.API.Middlewares;


public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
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
        catch (Exception ex)
        {
            await WriteExceptionAsync(context, ex);
        }
    }

    private async Task WriteExceptionAsync(HttpContext context, Exception exception)
    {
        HttpStatusCode statusCode;
        ApiResponse<object?> response;

        switch (exception)
        {
            case KeyNotFoundException ex:
                statusCode = HttpStatusCode.NotFound;
                response = ApiResponse.NotFound(ex.Message);
                break;

            case InvalidOperationException ex:
                statusCode = HttpStatusCode.BadRequest;
                response = ApiResponse.BadRequest(ex.Message);
                break;

            case ArgumentException ex:
                statusCode = HttpStatusCode.BadRequest;
                response = ApiResponse.BadRequest(ex.Message);
                break;

            case UnauthorizedAccessException ex:
                statusCode = HttpStatusCode.Unauthorized;
                response = ApiResponse.Unauthorized(ex.Message);
                break;

            default:
                statusCode = HttpStatusCode.InternalServerError;

                response = ApiResponse.InternalError(
                    "An unexpected error occurred."
                );

                break;
        }

        _logger.LogError(exception,
            "Unhandled Exception. TraceId: {TraceId}",
            context.TraceIdentifier);

        context.Response.Clear();
        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json";

        await context.Response.WriteAsync(
            JsonSerializer.Serialize(response));
    }
}

public static class ExceptionHandlingMiddlewareExtensions
{
    public static IApplicationBuilder UseGlobalExceptionHandler(
        this IApplicationBuilder app)
    {
        return app.UseMiddleware<ExceptionHandlingMiddleware>();
    }
}