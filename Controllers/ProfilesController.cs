using Users.API.Models.DTOs.Request;
using Users.API.Models.DTOs.Response;
using Users.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Users.API.Controllers;


[Authorize]
[Tags("Profiles")]
public class ProfilesController : BaseController
{
    private readonly IProfileService _profileService;

    public ProfilesController(IProfileService profileService) => _profileService = profileService;

    //  GET /api/profiles 

    // Get all profiles with generic pagination/search/filter/sort
    [Authorize(Roles = "Admin")]
    [HttpGet]
    [ProducesResponseType(200)]
    public async Task<IActionResult> GetAll([FromQuery] QueryParameters parameters, CancellationToken ct)
    {
        var result = await _profileService.GetAllProfilesAsync(parameters, ct);

        return OkResponse(result);
    }

    //  GET /api/profiles/me 

    // Get the current user's profile.
    [HttpGet("me")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetMyProfile(CancellationToken ct)
    {
        var result = await _profileService.GetProfileByUserIdAsync(CurrentUserId, ct);

        return OkResponse(result);
    }

    // ── GET /api/profiles/{userId} ────────────────────────────────────────────

    // Get a profile by userId. Admin can view any; users only their own.
    [HttpGet("{userId:int}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetByUserId(int userId, CancellationToken ct)
    {
        if (!IsAdmin && userId != CurrentUserId)
            return ForbiddenResponse("You can only view your own profile.");

        var result = await _profileService.GetProfileByUserIdAsync(userId, ct);

        return OkResponse(result);
    }

    //  POST /api/profiles 

    // Create a profile for the current user.
    [HttpPost]
    [ProducesResponseType(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Create([FromBody] CreateProfileRequest request, CancellationToken ct)
    {
        if (ValidateModel() is { } validationError) return validationError;

        var result = await _profileService.CreateProfileAsync(CurrentUserId, request, ct);

        return StatusCode(201, ApiResponse<UserProfileResponse>.Created(result));
    }

    //  PUT /api/profiles/me 

    // Update the current user's profile.
    [HttpPut("me")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateProfileRequest request, CancellationToken ct)
    {
        if (ValidateModel() is { } validationError) return validationError;

        var result = await _profileService.UpdateProfileAsync(CurrentUserId, request, ct);

        return OkResponse(result, "Profile updated successfully.");
    }

    //  PUT /api/profiles/{userId} 

    // Admin: update any user's profile.
    [Authorize(Roles = "Admin")]
    [HttpPut("{userId:int}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> UpdateByUserId(
        int userId, [FromBody] UpdateProfileRequest request, CancellationToken ct)
    {
        if (ValidateModel() is { } validationError) return validationError;

        var result = await _profileService.UpdateProfileAsync(userId, request, ct);

        return OkResponse(result, "Profile updated successfully.");
    }

    //  DELETE /api/profiles/me 

    // Delete the current user's profile.
    [HttpDelete("me")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DeleteMyProfile(CancellationToken ct)
    {
        await _profileService.DeleteProfileAsync(CurrentUserId, ct);

        return NoContentResponse("Profile deleted successfully.");
    }
}
