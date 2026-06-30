using System.ComponentModel.DataAnnotations;

namespace Users.API.Models.DTOs.Request;


public class SortDescriptor
{
    [Required(ErrorMessage = "Sort field is required.")]
    public string Field { get; set; } = string.Empty;

    public bool Descending { get; set; } = false;
}
