using System.ComponentModel.DataAnnotations;

namespace Users.API.Models.DTOs.Request;

public class UpdateRoleRequest
{
    [MaxLength(100)]
    public string? RoleName { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    public bool? IsActive { get; set; }
}
