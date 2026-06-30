using System.ComponentModel.DataAnnotations;

namespace Users.API.Models.DTOs.Request;

public class UpdateProfileRequest
{
    [MaxLength(1000)]
    public string? Bio { get; set; }

    public DateTime? DateOfBirth { get; set; }

    [Phone, MaxLength(20)]
    public string? PhoneNumber { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }
}
