using System.Security.Claims;
using Users.API.Models.DTOs.Response;
using Microsoft.AspNetCore.Mvc;

namespace Users.API.Controllers;


[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public abstract class BaseController : ControllerBase
{
    //  Current user 
    protected int CurrentUserId
    {
        get
        {
            var user = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new UnauthorizedAccessException("Authenticated user ID not found in token.");

            if (!int.TryParse(user, out var id))
                throw new UnauthorizedAccessException("Authenticated user ID in token is not valid.");

            return id;
        }
    }

    protected string? CurrentUserEmail => User.FindFirstValue(ClaimTypes.Email);

    protected bool IsAdmin => User.IsInRole("Admin");

    //  Response factory helpers 
    protected IActionResult OkResponse<T>(T data, string message = "Operation completed successfully.")
        => Ok(ApiResponse<T>.Ok(data, message));

    protected IActionResult CreatedResponse<T>(string routeName, object? routeValues, T data, string message = "Resource created successfully.")
        => CreatedAtRoute(routeName, routeValues, ApiResponse<T>.Created(data, message));

    protected IActionResult NoContentResponse(string message = "Operation completed successfully.")
        => Ok(ApiResponse<object?>.NoContent(message)); 

    protected IActionResult BadRequestResponse(string message, List<string>? errors = null)
        => BadRequest(ApiResponse<object?>.BadRequest(message, errors));

    protected IActionResult NotFoundResponse(string message)
        => NotFound(ApiResponse<object?>.NotFound(message));

    protected IActionResult ForbiddenResponse(string message = "Access denied.")
        => StatusCode(403, ApiResponse<object?>.Forbidden(message));

    protected IActionResult ConflictResponse(string message)
        => Conflict(ApiResponse<object?>.Conflict(message));

    protected IActionResult UnauthorizedResponse(string message = "Unauthorized.")
        => Unauthorized(ApiResponse<object?>.Unauthorized(message));

    // Validates ModelState and returns a structured validation error response.
    protected IActionResult? ValidateModel()
    {
        if (ModelState.IsValid) return null;

        var errors = ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage)
            .ToList();

        return UnprocessableEntity(ApiResponse<object?>.ValidationFailed(errors));
    }
}
