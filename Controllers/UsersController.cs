using Users.API.Models.DTOs.Request;
using Users.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Users.API.Controllers;


[Authorize]
[Tags("Users")]
public class UsersController : BaseController
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService) => _userService = userService;

    //  GET /api/users 
    // Get a paginated, searchable, filterable, sortable list of users. Admin only.
    [HttpGet]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> GetAll(
        [FromQuery] QueryParameters parameters,
        CancellationToken ct)
    {
        var result = await _userService.GetAllUsersAsync(parameters, ct);
        return OkResponse(result);
    }

    //  GET /api/users/me 
    // Get the currently authenticated user.
    [HttpGet("me")]
    [ProducesResponseType(200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetMe(CancellationToken ct)
    {
        var result = await _userService.GetCurrentUserAsync(CurrentUserId, ct);
        return OkResponse(result);
    }

    //  GET /api/users/{id} 
    // Get a user by ID. Admins can get any user; users can only get themselves.
    [HttpGet("{id:int}", Name = nameof(GetById))]
    [ProducesResponseType(200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        if (!IsAdmin && id != CurrentUserId)
            return ForbiddenResponse("You can only view your own account.");

        var result = await _userService.GetUserByIdAsync(id, ct);
        return OkResponse(result);
    }

    //  PUT /api/users/{id} 
    // Update a user. Admins can update anyone; users can only update themselves.
    [HttpPut("{id:int}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateUserRequest request,
        CancellationToken ct)
    {
        if (ValidateModel() is { } validationError) return validationError;

        if (!IsAdmin && id != CurrentUserId)
            return ForbiddenResponse("You can only update your own account.");

        var result = await _userService.UpdateUserAsync(id, request, ct);
        return OkResponse(result, "User updated successfully.");
    }

    //  DELETE /api/users/{id} 
    // Soft delete a user, sets IsActive = false.
    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        if (id == CurrentUserId)
            return BadRequestResponse("You cannot delete your own account.");

        await _userService.DeleteUserAsync(id, ct);
        return NoContentResponse("User deactivated successfully.");
    }
}
