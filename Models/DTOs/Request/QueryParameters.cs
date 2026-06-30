using System.ComponentModel.DataAnnotations;

namespace Users.API.Models.DTOs.Request;

public class QueryParameters
{
    private const int MaxPageSize = 100;
    private int _pageSize = 10;

    [Range(1, int.MaxValue, ErrorMessage = "PageNumber must be at least 1.")]
    public int PageNumber { get; set; } = 1;

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = Math.Clamp(value, 1, MaxPageSize);
    }

    public string? Search { get; set; }

    public List<QueryFilter> Filters { get; set; } = [];

    public List<SortDescriptor> Sorts { get; set; } = [];
}
