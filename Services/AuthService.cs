using AutoMapper;
using Users.API.Helpers;
using Users.API.Models.DTOs.Request;
using Users.API.Models.DTOs.Response;
using Users.API.Models.Entities;
using Users.API.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Users.API.Services;
public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ITokenService _tokenService;
    private readonly IEmailService _emailService;
    private readonly IMapper _mapper;
    private readonly AppSettings _appSettings;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ITokenService tokenService,
        IEmailService emailService,
        IMapper mapper,
        IOptions<AppSettings> appSettings,
        ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokenService = tokenService;
        _emailService = emailService;
        _mapper = mapper;
        _appSettings = appSettings.Value;
        _logger = logger;
    }

    public async Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser is not null)
            throw new InvalidOperationException("A user with this email already exists.");

        var user = _mapper.Map<ApplicationUser>(request);
        user.UserName = request.Email;
        user.EmailConfirmed = false;

        var createResult = await _userManager.CreateAsync(user);

        if (!createResult.Succeeded)
        {
            var errors = createResult.Errors.Select(e => e.Description).ToList();
            throw new InvalidOperationException(string.Join(" | ", errors));
        }

        await _userManager.AddToRoleAsync(user, "User");

        var confirmationToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);

        var confirmationLink = $"{_appSettings.BaseUrl}/api/auth/confirm-email?email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(confirmationToken)}";

        await _emailService.SendEmailConfirmationAsync(user.Email!, user.FirstName, confirmationLink, ct);

        _logger.LogInformation("New user registered: {Email} (Id: {UserId})", user.Email, user.Id);

        var roles = await _userManager.GetRolesAsync(user);

        //var token = _tokenService.GenerateJwtToken(user, roles);

        var userResponse = _mapper.Map<UserResponse>(user);

        userResponse.Roles = roles;

        return userResponse;
    }


    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email)
            ?? throw new UnauthorizedAccessException("Invalid email or password.");

        if (!user.IsActive)
            throw new UnauthorizedAccessException("Your account has been deactivated. Please contact support.");

        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);

        if (result.IsLockedOut)
            throw new UnauthorizedAccessException("Account is locked due to multiple failed login attempts. Try again later.");

        if (result.IsNotAllowed)
            throw new UnauthorizedAccessException("Email not confirmed. Please check your inbox.");

        if (!result.Succeeded)
            throw new UnauthorizedAccessException("Invalid email or password.");

        var roles = await _userManager.GetRolesAsync(user);

        var token = _tokenService.GenerateJwtToken(user, roles);

        _logger.LogInformation("User logged in: {Email} (Id: {UserId})", user.Email, user.Id);

        var userResponse = _mapper.Map<UserResponse>(user);

        userResponse.Roles = roles;

        return new AuthResponse
        {
            Token = token,
            TokenExpiry = DateTime.UtcNow.AddHours(1),
            User = userResponse
        };
    }

    public async Task SetPasswordAsync(SetPasswordRequest request, CancellationToken ct = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email)
            ?? throw new KeyNotFoundException("User not found.");

        if (!user.EmailConfirmed)
            throw new InvalidOperationException("Please confirm your email first.");

        if (await _userManager.HasPasswordAsync(user))
            throw new InvalidOperationException("Password has already been set.");

        var result = await _userManager.ResetPasswordAsync(
            user,
            request.Token,
            request.Password);

        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description);
            throw new InvalidOperationException(
                $"Password creation failed: {string.Join(", ", errors)}");
        }

        await _emailService.SendWelcomeEmailAsync(user.Email!, user.FirstName, ct);

        _logger.LogInformation("Password set successfully for {Email}", user.Email);
    }

    public async Task<ConfirmEmailResponse> ConfirmEmailAsync(ConfirmEmailRequest request,
      CancellationToken ct = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email)
            ?? throw new KeyNotFoundException("User not found.");

        if (user.EmailConfirmed)
            throw new InvalidOperationException("Email is already confirmed.");

        var result = await _userManager.ConfirmEmailAsync(user, request.Token);

        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description);
            throw new InvalidOperationException(
                $"Email confirmation failed: {string.Join(", ", errors)}");
        }

        var passwordToken = await _userManager.GeneratePasswordResetTokenAsync(user);

        _logger.LogInformation("Email confirmed for user: {Email}", user.Email);

        return new ConfirmEmailResponse
        {
            Email = user.Email!,
            PasswordToken = passwordToken
        };
    }


    public async Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);

        if (user is null || !user.IsActive)
        {
            _logger.LogWarning("Forgot password requested for non-existent or inactive email: {Email}", request.Email);
            
            return;
        }

        var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        
        var resetLink = $"{_appSettings.BaseUrl}/api/auth/reset-password?email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(resetToken)}";

        await _emailService.SendPasswordResetAsync(user.Email!, user.FirstName, resetLink, ct);
        
        _logger.LogInformation("Password reset email sent to: {Email}", user.Email);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email)
            ?? throw new KeyNotFoundException("User not found.");

        var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description);
            throw new InvalidOperationException($"Password reset failed: {string.Join(", ", errors)}");
        }

        _logger.LogInformation("Password reset successful for: {Email}", user.Email);
    }

    public async Task ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new KeyNotFoundException("User not found.");

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description);
            throw new InvalidOperationException($"Password change failed: {string.Join(", ", errors)}");
        }

        _logger.LogInformation("Password changed for user: {UserId}", userId);
    }
}
