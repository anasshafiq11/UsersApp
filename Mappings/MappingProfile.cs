using AutoMapper;
using Users.API.Models.DTOs.Request;
using Users.API.Models.DTOs.Response;
using Users.API.Models.Entities;

namespace Users.API.Mappings;


public class MappingProfile : Profile
{
    public MappingProfile()
    {
        //  User 
        CreateMap<ApplicationUser, UserResponse>()
            .ForMember(dest => dest.Roles,
                       opt => opt.MapFrom(src => src.UserRoles.Select(ur => ur.Role.RoleName)));

        CreateMap<RegisterRequest, ApplicationUser>()
            .ForMember(dest => dest.UserName, opt => opt.MapFrom(src => src.Email))
            .ForMember(dest => dest.Email,    opt => opt.MapFrom(src => src.Email))
            .ForMember(dest => dest.Id,                 opt => opt.Ignore())
            .ForMember(dest => dest.NormalizedEmail,    opt => opt.Ignore())
            .ForMember(dest => dest.NormalizedUserName,  opt => opt.Ignore())
            .ForMember(dest => dest.PasswordHash,       opt => opt.Ignore())
            .ForMember(dest => dest.SecurityStamp,      opt => opt.Ignore())
            .ForMember(dest => dest.ConcurrencyStamp,   opt => opt.Ignore());

        CreateMap<UpdateUserRequest, ApplicationUser>()
            .ForAllMembers(opt => opt.Condition((src, dest, srcMember) => srcMember != null));

        //  Profile 
        CreateMap<UserProfile, UserProfileResponse>();
        CreateMap<CreateProfileRequest, UserProfile>();
        CreateMap<UpdateProfileRequest, UserProfile>()
            .ForAllMembers(opt => opt.Condition((src, dest, srcMember) => srcMember != null));

        //  Role 
        CreateMap<Role, RoleResponse>()
            .ForMember(dest => dest.UserCount,
                       opt => opt.MapFrom(src => src.UserRoles.Count));

        CreateMap<CreateRoleRequest, Role>();
        CreateMap<UpdateRoleRequest, Role>()
            .ForAllMembers(opt => opt.Condition((src, dest, srcMember) => srcMember != null));
    }
}
