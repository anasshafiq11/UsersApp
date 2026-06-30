namespace Users.API.Models.DTOs.Response;

public class AuthResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime TokenExpiry { get; set; }
    public UserResponse User { get; set; } = null!;
}
