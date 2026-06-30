using AutoMapper;
using Users.API.Helpers;
using Users.API.Models.DTOs.Request;
using Users.API.Models.DTOs.Response;
using Users.API.Models.Entities;
using Users.API.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Users.API.Services;
public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IMapper _mapper;
    private readonly ILogger<UserService> _logger;

  
    private static readonly string[] AllowedQueryColumns =
    [
        nameof(ApplicationUser.Id),
        nameof(ApplicationUser.FirstName),
        nameof(ApplicationUser.LastName),
        nameof(ApplicationUser.Email),
        nameof(ApplicationUser.PhoneNumber),
        nameof(ApplicationUser.IsActive),
        nameof(ApplicationUser.CreatedAt),
        nameof(ApplicationUser.UpdatedAt)
    ];

    public UserService(
        UserManager<ApplicationUser> userManager,
        IMapper mapper,
        ILogger<UserService> logger)
    {
        _userManager = userManager;
        _mapper = mapper;
        _logger = logger;
    }


    public async Task<PagedResult<UserResponse>> GetAllUsersAsync(
        QueryParameters parameters, CancellationToken ct = default)
    {
        var query = _userManager.Users
            .Include(u => u.Profile)
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .AsNoTracking();
        Console.WriteLine("Parameters count: ", parameters.Filters.Count);
        query = QueryHelper.ApplyQuery(query, parameters, AllowedQueryColumns);

        var (totalCount, users) = await QueryHelper.ToPagedListAsync(
            query,
            parameters.PageNumber,
            parameters.PageSize,
            countAsync: (q, token) => q.CountAsync(token),
            toListAsync: (q, token) => q.ToListAsync(token),
            ct);

        var responses = new List<UserResponse>(users.Count);
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var response = _mapper.Map<UserResponse>(user);
            response.Roles = roles;
            responses.Add(response);
        }

        return PagedResult<UserResponse>.Create(responses, totalCount, parameters.PageNumber, parameters.PageSize);
    }

    public async Task<UserResponse> GetUserByIdAsync(int userId, CancellationToken ct = default)
    {
        var user = await GetUserWithIncludesAsync(userId, ct)
            ?? throw new KeyNotFoundException($"User with ID '{userId}' not found.");

        var roles = await _userManager.GetRolesAsync(user);

        var response = _mapper.Map<UserResponse>(user);
        response.Roles = roles;

        return response;
    }

    public async Task<UserResponse> GetCurrentUserAsync(int userId, CancellationToken ct = default)
        => await GetUserByIdAsync(userId, ct);


    public async Task<UserResponse> UpdateUserAsync(
        int userId, UpdateUserRequest request, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new KeyNotFoundException($"User with ID '{userId}' not found.");

        if (!string.IsNullOrWhiteSpace(request.FirstName))   user.FirstName   = request.FirstName;
        if (!string.IsNullOrWhiteSpace(request.LastName))    user.LastName    = request.LastName;
        if (!string.IsNullOrWhiteSpace(request.PhoneNumber)) user.PhoneNumber = request.PhoneNumber;

        user.UpdatedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description);
            throw new InvalidOperationException($"Update failed: {string.Join(", ", errors)}");
        }

        _logger.LogInformation("User {UserId} updated", userId);
        return await GetUserByIdAsync(userId, ct);
    }


    public async Task DeleteUserAsync(int userId, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new KeyNotFoundException($"User with ID '{userId}' not found.");

        user.IsActive = false;
        user.UpdatedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description);
            throw new InvalidOperationException($"Delete failed: {string.Join(", ", errors)}");
        }

        _logger.LogInformation("User {UserId} deactivated (soft delete)", userId);
    }

    //  Private helpers 

    private async Task<ApplicationUser?> GetUserWithIncludesAsync(int userId, CancellationToken ct)
        => await _userManager.Users
            .Include(u => u.Profile)
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);
}
