using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Users.API.Models.Entities;
public class ApplicationUser : IdentityUser<int>
{
    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public UserProfile? Profile { get; set; }

    public ICollection<UserRole> UserRoles { get; set; } = [];
}
