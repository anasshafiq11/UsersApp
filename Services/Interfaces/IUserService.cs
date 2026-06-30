using Users.API.Models.DTOs.Request;
using Users.API.Models.DTOs.Response;

namespace Users.API.Services.Interfaces;

public interface IUserService
{
    Task<PagedResult<UserResponse>> GetAllUsersAsync(QueryParameters parameters, CancellationToken ct = default);

    Task<UserResponse> GetUserByIdAsync(int userId, CancellationToken ct = default);

    Task<UserResponse> UpdateUserAsync(int userId, UpdateUserRequest request, CancellationToken ct = default);

    Task DeleteUserAsync(int userId, CancellationToken ct = default);

    Task<UserResponse> GetCurrentUserAsync(int userId, CancellationToken ct = default);
}
