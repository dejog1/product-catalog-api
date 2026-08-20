namespace ProductCatalog.Service.Dtos;

public class CategoryQueryParameters
{
    private const int MaxPageSize = 100;
    private int _pageSize = 10;

    /// <summary>Optional case-insensitive substring match against the category name.</summary>
    public string? Search { get; set; }

    /// <summary>"name" (default).</summary>
    public string? SortBy { get; set; }

    public bool SortDescending { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value is < 1 or > MaxPageSize ? _pageSize : value;
    }
}
