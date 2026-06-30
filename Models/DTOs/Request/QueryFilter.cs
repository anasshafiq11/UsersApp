using System.ComponentModel.DataAnnotations;
using Users.API.Models.Enums;

namespace Users.API.Models.DTOs.Request;


public class QueryFilter
{
    [Required(ErrorMessage = "Filter field is required.")]
    public string Field { get; set; } = string.Empty;

    public FilterOperator Operator { get; set; } = FilterOperator.Contains;

    [Required(ErrorMessage = "Filter value is required.")]
    public string Value { get; set; } = string.Empty;
}
