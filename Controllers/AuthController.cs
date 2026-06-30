using Users.API.Models.DTOs.Request;
using Users.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Users.API.Models.DTOs.Response;

namespace Users.API.Controllers;


[Tags("Authentication")]
[Authorize]
public class AuthController : BaseController
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService) => _authService = authService;

    //  /api/auth/register 
    // Register a new user. Sends email confirmation link.

    [Authorize(Roles = "Admin")]
    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<UserResponse>), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken ct)
    {
        if (ValidateModel() is { } validationError) return validationError;

        var result = await _authService.RegisterAsync(request, ct);
        return CreatedResponse(nameof(UsersController.GetById), new { id = result.Id }, result, "User registered. Email sent for confirmation.");
    }

    //  POST /api/auth/login
    // Login and receive a JWT token.
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        if (ValidateModel() is { } validationError) return validationError;

        var result = await _authService.LoginAsync(request, ct);
        return OkResponse(result, "Login successful.");
    }

    //  GET /api/auth/confirm-email 
    // Confirm email address via token from the confirmation email.
    [AllowAnonymous]
    [HttpGet("confirm-email")]
    [ProducesResponseType(typeof(ApiResponse<ConfirmEmailResponse>), 200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> ConfirmEmail([FromQuery] ConfirmEmailRequest request,          CancellationToken ct)
    {
        if (ValidateModel() is { } validationError) return validationError;

        var response = await _authService.ConfirmEmailAsync(request, ct);

        return OkResponse(response,
            "Email confirmed successfully. Kindly set your password.");
    }
    [AllowAnonymous]
    [HttpPost("set-password")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetPassword(
      [FromBody] SetPasswordRequest request,CancellationToken ct)
    {
        if (ValidateModel() is { } validationError)
            return validationError;

        await _authService.SetPasswordAsync(request, ct);

        return OkResponse<object?>(null, "Password has been set successfully. You can now log in.");

    }

    //  POST /api/auth/forgot-password
    // Request a password reset email. 
    [AllowAnonymous]
    [HttpPost("forgot-password")]
    [ProducesResponseType(200)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
    {
        if (ValidateModel() is { } validationError) return validationError;

        await _authService.ForgotPasswordAsync(request, ct);

        return OkResponse<object?>(null, "A reset link has been sent.");
    }

    //  POST /api/auth/reset-password
    // Reset password using the token from the reset email.
    [AllowAnonymous]
    [HttpPost("reset-password")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request,
        CancellationToken ct)
    {
        if (ValidateModel() is { } validationError) return validationError;

        await _authService.ResetPasswordAsync(request, ct);

        return OkResponse<object?>(null, "Password reset successfully. Please log in with your new password.");
    }

    //  PUT /api/auth/change-password 
    // Change the current user's password.
    [Authorize]
    [HttpPut("change-password")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        if (ValidateModel() is { } validationError) return validationError;

        await _authService.ChangePasswordAsync(CurrentUserId, request, ct);

        return OkResponse<object?>(null, "Password changed successfully.");
    }
}
