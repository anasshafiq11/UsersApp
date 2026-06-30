using System.ComponentModel.DataAnnotations;

namespace Users.API.Models.DTOs.Request;

public class CreateRoleRequest
{
    [Required, MaxLength(100)]
    public string RoleName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }
}
