using Users.API.Models.DTOs.Request;
using Users.API.Models.DTOs.Response;

namespace Users.API.Services.Interfaces;

public interface IProfileService
{
    Task<UserProfileResponse> GetProfileByUserIdAsync(int userId, CancellationToken ct = default);

    Task<UserProfileResponse> CreateProfileAsync(int userId, CreateProfileRequest request, CancellationToken ct = default);

    Task<UserProfileResponse> UpdateProfileAsync(int userId, UpdateProfileRequest request, CancellationToken ct = default);

    Task DeleteProfileAsync(int userId, CancellationToken ct = default);

    Task<PagedResult<UserProfileResponse>> GetAllProfilesAsync(QueryParameters parameters, CancellationToken ct = default);
}
