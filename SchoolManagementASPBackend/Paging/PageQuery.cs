using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace SchoolManagementASPBackend.Paging;

public sealed class PageQuery
{
    [FromQuery(Name = "page")]
    [DefaultValue(1)]
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [FromQuery(Name = "pageSize")]
    [DefaultValue(10)]
    [Range(1, 100)]
    public int PageSize { get; set; } = 10;

    [FromQuery(Name = "sortBy")]
    public string? SortBy { get; set; }

    [FromQuery(Name = "sortDescending")]
    public bool SortDescending
    {
        get => RequestedDescending ?? false;
        set => RequestedDescending = value;
    }

    internal bool? RequestedDescending { get; private set; }

    internal long Offset => (Page - 1L) * PageSize;

    internal void Validate()
    {
        if (Page < 1)
            throw new ArgumentException("Page number must be greater than zero.");

        if (PageSize is < 1 or > 100)
            throw new ArgumentException("Page size must be between 1 and 100.");
    }
}
