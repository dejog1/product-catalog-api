namespace ProductCatalog.Service.Dtos;

public class ProductQueryParameters
{
    private const int MaxPageSize = 100;
    private int _pageSize = 10;

    public int? CategoryId { get; set; }

    public decimal? MinPrice { get; set; }

    public decimal? MaxPrice { get; set; }

    public bool? IsActive { get; set; }

    /// <summary>When true, only products with StockQuantity &gt; 0 are returned.</summary>
    public bool? InStock { get; set; }

    /// <summary>"price", "name" or "createdAt" (default: "createdAt").</summary>
    public string? SortBy { get; set; }

    public bool SortDescending { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize
    {
        get => _pageSize;
        // Silently clamp instead of throwing: an out-of-range page size is a
        // client mistake we can absorb, not a reason to fail the whole request.
        set => _pageSize = value is < 1 or > MaxPageSize ? _pageSize : value;
    }
}
