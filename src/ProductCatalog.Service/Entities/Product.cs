using System.ComponentModel.DataAnnotations;

namespace ProductCatalog.Service.Entities;

public class Product
{
    public int Id { get; set; }

    public int CategoryId { get; set; }

    public ProductCategory Category { get; set; } = null!;

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    // Storage type for this column is configured in AppDbContext.OnModelCreating
    // (SQLite can't ORDER BY a decimal column, so it's persisted as double there).
    public decimal Price { get; set; }

    public int StockQuantity { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
