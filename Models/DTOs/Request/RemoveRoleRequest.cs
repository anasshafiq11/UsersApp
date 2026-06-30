using System.ComponentModel.DataAnnotations;

namespace Users.API.Models.DTOs.Request;

public class RemoveRoleRequest
{
    [Required]
    public int UserId { get; set; }

    [Required]
    public int RoleId { get; set; }
}
