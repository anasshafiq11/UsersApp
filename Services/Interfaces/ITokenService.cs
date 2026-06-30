using Users.API.Models.Entities;

namespace Users.API.Services.Interfaces;

public interface ITokenService
{
    string GenerateJwtToken(ApplicationUser user, IList<string> roles);

    string GenerateSecureToken();
}
