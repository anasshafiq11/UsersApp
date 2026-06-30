using System.ComponentModel.DataAnnotations;

namespace Users.API.Models.DTOs.Request;

public class ForgotPasswordRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}
