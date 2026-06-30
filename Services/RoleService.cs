using AutoMapper;
using Users.API.Models.DTOs.Request;
using Users.API.Models.DTOs.Response;
using Users.API.Models.Entities;
using Users.API.Repositories.Interfaces;
using Users.API.Helpers;
using Users.API.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Users.API.Services;

public class RoleService : IRoleService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IMapper _mapper;
    private readonly ILogger<RoleService> _logger;

    private static readonly string[] AllowedRoleColumns =
    [
        nameof(Role.RoleId),
        nameof(Role.RoleName),
        nameof(Role.Description),
        nameof(Role.IsActive),
        nameof(Role.CreatedAt),
        nameof(Role.UpdatedAt)
    ];

    private static readonly string[] AllowedUserColumns =
    [
        nameof(ApplicationUser.Id),
        nameof(ApplicationUser.FirstName),
        nameof(ApplicationUser.LastName),
        nameof(ApplicationUser.Email),
        nameof(ApplicationUser.IsActive),
        nameof(ApplicationUser.CreatedAt)
    ];

    public RoleService(
        IUnitOfWork unitOfWork,
        UserManager<ApplicationUser> userManager,
        IMapper mapper,
        ILogger<RoleService> logger)
    {
        _unitOfWork = unitOfWork;
        _userManager = userManager;
        _mapper = mapper;
        _logger = logger;
    }


    public async Task<PagedResult<RoleResponse>> GetAllRolesAsync(
        QueryParameters parameters, CancellationToken ct = default)
    {
        var paged = await _unitOfWork.Roles.GetPagedAsync(parameters, AllowedRoleColumns, ct: ct);

        var items = _mapper.Map<IEnumerable<RoleResponse>>(paged.Items);

        return PagedResult<RoleResponse>.Create(items, paged.TotalCount, paged.PageNumber, paged.PageSize);
    }

    public async Task<RoleResponse> GetRoleByIdAsync(int roleId, CancellationToken ct = default)
    {
        var role = await _unitOfWork.Roles.GetByIdAsync(roleId, ct)
            ?? throw new KeyNotFoundException($"Role with ID {roleId} not found.");

        return _mapper.Map<RoleResponse>(role);
    }

    public async Task<RoleResponse> CreateRoleAsync(CreateRoleRequest request, CancellationToken ct = default)
    {
        var exists = await _unitOfWork.Roles.ExistsAsync(
            r => r.RoleName.ToLower() == request.RoleName.ToLower(), ct);

        if (exists)
            throw new InvalidOperationException($"Role '{request.RoleName}' already exists.");

        var role = _mapper.Map<Role>(request);
        role.CreatedAt = DateTime.UtcNow;

        await _unitOfWork.Roles.AddAsync(role, ct);
        
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("Role '{RoleName}' created (Id: {RoleId})", role.RoleName, role.RoleId);
        
        return _mapper.Map<RoleResponse>(role);
    }

    public async Task<RoleResponse> UpdateRoleAsync(int roleId, UpdateRoleRequest request, CancellationToken ct = default)
    {
        var role = await _unitOfWork.Roles.GetByIdAsync(roleId, ct)
            ?? throw new KeyNotFoundException($"Role with ID {roleId} not found.");

        if (!string.IsNullOrWhiteSpace(request.RoleName) &&
            !string.Equals(role.RoleName, request.RoleName, StringComparison.OrdinalIgnoreCase))
        {
            var nameExists = await _unitOfWork.Roles.ExistsAsync(
                r => r.RoleName.ToLower() == request.RoleName.ToLower() && r.RoleId != roleId, ct);
            
            if (nameExists)
                throw new InvalidOperationException($"Role name '{request.RoleName}' is already taken.");

            role.RoleName = request.RoleName;
        }

        if (request.Description != null) role.Description = request.Description;
        
        if (request.IsActive.HasValue)   role.IsActive     = request.IsActive.Value;
        
        role.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Roles.Update(role);
        
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("Role {RoleId} updated", roleId);
        
        return _mapper.Map<RoleResponse>(role);
    }

    public async Task DeleteRoleAsync(int roleId, CancellationToken ct = default)
    {
        var role = await _unitOfWork.Roles.GetByIdAsync(roleId, ct)
            ?? throw new KeyNotFoundException($"Role with ID {roleId} not found.");

        var hasUsers = await _unitOfWork.UserRoles.ExistsAsync(ur => ur.RoleId == roleId, ct);
        
        if (hasUsers)
            throw new InvalidOperationException("Cannot delete a role that is assigned to users. Remove assignments first.");

        _unitOfWork.Roles.Delete(role);
        
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("Role {RoleId} deleted", roleId);
    }


    public async Task AssignRoleToUserAsync(AssignRoleRequest request, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(request.UserId.ToString())
            ?? throw new KeyNotFoundException($"User '{request.UserId}' not found.");

        var roleExists = await _unitOfWork.Roles.ExistsAsync(r => r.RoleId == request.RoleId, ct);

        if (!roleExists)
            throw new KeyNotFoundException($"Role {request.RoleId} not found.");

        var alreadyAssigned = await _unitOfWork.UserRoles.ExistsAsync(
            ur => ur.UserId == request.UserId && ur.RoleId == request.RoleId, ct);

        if (alreadyAssigned)
            throw new InvalidOperationException("User already has this role.");

        var userRole = new UserRole
        {
            UserId = request.UserId,
            RoleId = request.RoleId,
            AssignedAt = DateTime.UtcNow
        };

        await _unitOfWork.UserRoles.AddAsync(userRole, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("Role {RoleId} assigned to user {UserId}", request.RoleId, request.UserId);
    }

    public async Task RemoveRoleFromUserAsync(RemoveRoleRequest request, CancellationToken ct = default)
    {
        var pagedResult = await _unitOfWork.UserRoles.GetPagedAsync(
            new QueryParameters { PageSize = 1 },
            [nameof(UserRole.UserRoleId), nameof(UserRole.UserId), nameof(UserRole.RoleId)],
            ur => ur.UserId == request.UserId && ur.RoleId == request.RoleId,
            ct);

        var userRole = pagedResult.Items.FirstOrDefault()
            ?? throw new KeyNotFoundException("This role assignment does not exist.");

        _unitOfWork.UserRoles.Delete(userRole);
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("Role {RoleId} removed from user {UserId}", request.RoleId, request.UserId);
    }

    public async Task<IEnumerable<RoleResponse>> GetRolesForUserAsync(int userId, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            throw new KeyNotFoundException($"User '{userId}' not found.");

        var userRoles = _unitOfWork.UserRoles.Query()
            .Where(ur => ur.UserId == userId)
            .Select(ur => ur.Role)
            .ToList();

        return _mapper.Map<IEnumerable<RoleResponse>>(userRoles);
    }

    public async Task<PagedResult<UserResponse>> GetUsersWithRoleAsync(
        int roleId, QueryParameters parameters, CancellationToken ct = default)
    {
        var roleExists = await _unitOfWork.Roles.ExistsAsync(r => r.RoleId == roleId, ct);
        if (!roleExists)
            throw new KeyNotFoundException($"Role {roleId} not found.");

        var userIds = _unitOfWork.UserRoles.Query()
            .Where(ur => ur.RoleId == roleId)
            .Select(ur => ur.UserId)
            .ToList();

        var usersQuery = _userManager.Users
            .Where(u => userIds.Contains(u.Id))
            .AsNoTracking();

        usersQuery = QueryHelper.ApplyQuery(usersQuery, parameters, AllowedUserColumns);

        var (totalCount, users) = await QueryHelper.ToPagedListAsync(
            usersQuery,
            parameters.PageNumber,
            parameters.PageSize,
            countAsync: (q, token) => q.CountAsync(token),
            toListAsync: (q, token) => q.ToListAsync(token),
            ct);

        var responses = new List<UserResponse>(users.Count);
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var resp = _mapper.Map<UserResponse>(user);
            resp.Roles = roles;
            responses.Add(resp);
        }

        return PagedResult<UserResponse>.Create(responses, totalCount, parameters.PageNumber, parameters.PageSize);
    }
}
