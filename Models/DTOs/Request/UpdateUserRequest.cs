using System.ComponentModel.DataAnnotations;

namespace Users.API.Models.DTOs.Request;

public class UpdateUserRequest
{
    [MaxLength(100)]
    public string? FirstName { get; set; }

    [MaxLength(100)]
    public string? LastName { get; set; }

    [Phone, MaxLength(20)]
    public string? PhoneNumber { get; set; }
}
