using Users.API.Models.DTOs.Request;
using Users.API.Models.DTOs.Response;

namespace Users.API.Services.Interfaces;

public interface IRoleService
{
    Task<PagedResult<RoleResponse>> GetAllRolesAsync(QueryParameters parameters, CancellationToken ct = default);
    Task<RoleResponse> GetRoleByIdAsync(int roleId, CancellationToken ct = default);
    Task<RoleResponse> CreateRoleAsync(CreateRoleRequest request, CancellationToken ct = default);
    Task<RoleResponse> UpdateRoleAsync(int roleId, UpdateRoleRequest request, CancellationToken ct = default);
    Task DeleteRoleAsync(int roleId, CancellationToken ct = default);

    // Many to many operations
    Task AssignRoleToUserAsync(AssignRoleRequest request, CancellationToken ct = default);
    Task RemoveRoleFromUserAsync(RemoveRoleRequest request, CancellationToken ct = default);
    Task<IEnumerable<RoleResponse>> GetRolesForUserAsync(int userId, CancellationToken ct = default);
    Task<PagedResult<UserResponse>> GetUsersWithRoleAsync(int roleId, QueryParameters parameters, CancellationToken ct = default);
}
