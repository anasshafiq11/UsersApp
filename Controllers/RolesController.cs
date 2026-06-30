using Users.API.Models.DTOs.Request;
using Users.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Users.API.Controllers;


[Authorize]
[Tags("Roles")]
public class RolesController : BaseController
{
    private readonly IRoleService _roleService;

    public RolesController(IRoleService roleService) => _roleService = roleService;

    //  GET /api/roles 

    // Get all roles with generic pagination/search/filter/sort. 
    [HttpGet]
    [ProducesResponseType(200)]
    public async Task<IActionResult> GetAll([FromQuery] QueryParameters parameters, CancellationToken ct)
    {
        var result = await _roleService.GetAllRolesAsync(parameters, ct);
        return OkResponse(result);
    }

    //  GET /api/roles/{id} 

    // Get a role by ID.
    [HttpGet("{id:int}", Name = nameof(GetRoleById))]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetRoleById(int id, CancellationToken ct)
    {
        var result = await _roleService.GetRoleByIdAsync(id, ct);
        return OkResponse(result);
    }

    //  POST /api/roles 

    // Create a new role. Admin only.
    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ProducesResponseType(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Create([FromBody] CreateRoleRequest request, CancellationToken ct)
    {
        if (ValidateModel() is { } validationError) return validationError;

        var result = await _roleService.CreateRoleAsync(request, ct);
        return CreatedResponse(nameof(GetRoleById), new { id = result.RoleId }, result, "Role created successfully.");
    }

    //  PUT /api/roles/{id} 

    // Update a role. Admin only.
    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateRoleRequest request, CancellationToken ct)
    {
        if (ValidateModel() is { } validationError) return validationError;

        var result = await _roleService.UpdateRoleAsync(id, request, ct);
        return OkResponse(result, "Role updated successfully.");
    }

    //  DELETE /api/roles/{id} 

    // Delete a role. Admin only. Fails if users are assigned to it.
    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _roleService.DeleteRoleAsync(id, ct);
        return NoContentResponse("Role deleted successfully.");
    }


    // Assign a role to a user. Admin only.
    [Authorize(Roles = "Admin")]
    [HttpPost("assign")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> AssignRole([FromBody] AssignRoleRequest request, CancellationToken ct)
    {
        if (ValidateModel() is { } validationError) return validationError;

        await _roleService.AssignRoleToUserAsync(request, ct);
        return OkResponse<object?>(null, "Role assigned to user successfully.");
    }

    // Remove a role from a user. Admin only.
    [Authorize(Roles = "Admin")]
    [HttpPost("remove")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> RemoveRole([FromBody] RemoveRoleRequest request, CancellationToken ct)
    {
        if (ValidateModel() is { } validationError) return validationError;

        await _roleService.RemoveRoleFromUserAsync(request, ct);
        return OkResponse<object?>(null, "Role removed from user successfully.");
    }

    // Get all roles assigned to a specific user.
    [HttpGet("user/{userId:int}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetRolesForUser(int userId, CancellationToken ct)
    {
        if (!IsAdmin && userId != CurrentUserId)
            return ForbiddenResponse("You can only view your own roles.");

        var result = await _roleService.GetRolesForUserAsync(userId, ct);
        return OkResponse(result);
    }

    // Get all users with a specific role
    [Authorize(Roles = "Admin")]
    [HttpGet("{id:int}/users")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetUsersWithRole(
        int id,
        [FromQuery] QueryParameters parameters,
        CancellationToken ct)
    {
        var result = await _roleService.GetUsersWithRoleAsync(id, parameters, ct);
        return OkResponse(result);
    }
}
