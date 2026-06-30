using AutoMapper;
using Users.API.Models.DTOs.Request;
using Users.API.Models.DTOs.Response;
using Users.API.Models.Entities;
using Users.API.Repositories.Interfaces;
using Users.API.Services.Interfaces;

namespace Users.API.Services;

public class ProfileService : IProfileService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<ProfileService> _logger;

    private static readonly string[] AllowedQueryColumns =
    [
        nameof(UserProfile.ProfileId),
        nameof(UserProfile.Bio),
        nameof(UserProfile.DateOfBirth),
        nameof(UserProfile.PhoneNumber),
        nameof(UserProfile.Address),
        nameof(UserProfile.CreatedAt),
        nameof(UserProfile.UpdatedAt),
        nameof(UserProfile.UserId)
    ];

    public ProfileService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<ProfileService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<UserProfileResponse> GetProfileByUserIdAsync(int userId, CancellationToken ct = default)
    {
        var profile = await GetProfileOrThrowAsync(userId, ct);
        return _mapper.Map<UserProfileResponse>(profile);
    }

    public async Task<PagedResult<UserProfileResponse>> GetAllProfilesAsync(
        QueryParameters parameters, CancellationToken ct = default)
    {
        var paged = await _unitOfWork.Profiles.GetPagedAsync(parameters, AllowedQueryColumns, ct: ct);

        var items = _mapper.Map<IEnumerable<UserProfileResponse>>(paged.Items);
        return PagedResult<UserProfileResponse>.Create(items, paged.TotalCount, paged.PageNumber, paged.PageSize);
    }

    public async Task<UserProfileResponse> CreateProfileAsync(
        int userId, CreateProfileRequest request, CancellationToken ct = default)
    {
        var exists = await _unitOfWork.Profiles.ExistsAsync(p => p.UserId == userId, ct);
        if (exists)
            throw new InvalidOperationException("A profile already exists for this user.");

        var profile = _mapper.Map<UserProfile>(request);
        profile.UserId = userId;
        profile.CreatedAt = DateTime.UtcNow;

        await _unitOfWork.Profiles.AddAsync(profile, ct);

        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("Profile created for user {UserId}", userId);

        return _mapper.Map<UserProfileResponse>(profile);
    }

    public async Task<UserProfileResponse> UpdateProfileAsync(
        int userId, UpdateProfileRequest request, CancellationToken ct = default)
    {
        var profile = await GetProfileOrThrowAsync(userId, ct);

        if (request.Bio != null)
            profile.Bio = request.Bio;
        if (request.DateOfBirth != null) 
            profile.DateOfBirth = request.DateOfBirth;
        if (request.PhoneNumber != null) 
            profile.PhoneNumber = request.PhoneNumber;
        if (request.Address != null)     
            profile.Address = request.Address;

        profile.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Profiles.Update(profile);

        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("Profile updated for user {UserId}", userId);

        return _mapper.Map<UserProfileResponse>(profile);
    }

    public async Task DeleteProfileAsync(int userId, CancellationToken ct = default)
    {
        var profile = await GetProfileOrThrowAsync(userId, ct);

        _unitOfWork.Profiles.Delete(profile);

        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("Profile deleted for user {UserId}", userId);
    }

    //  Helpers

    private async Task<UserProfile> GetProfileOrThrowAsync(int userId, CancellationToken ct)
    {
        var profiles = await _unitOfWork.Profiles.GetPagedAsync(
            new QueryParameters { PageSize = 1 },
            AllowedQueryColumns,
            p => p.UserId == userId,
            ct);

        var profile = profiles.Items.FirstOrDefault()
            ?? throw new KeyNotFoundException($"No profile found for user '{userId}'.");

        return profile;
    }
}
