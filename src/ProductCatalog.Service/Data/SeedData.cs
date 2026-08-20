using Microsoft.EntityFrameworkCore;
using ProductCatalog.Service.Entities;

namespace ProductCatalog.Service.Data;

/// <summary>
/// Seed data applied via EF Core's HasData mechanism, so it becomes part of the
/// generated migration (deterministic, versioned) instead of code that runs at
/// application startup.
/// </summary>
public static class SeedData
{
    // HasData requires deterministic values, so timestamps are fixed literals
    // rather than DateTime.UtcNow (which would produce a new migration every build).
    private static readonly DateTime SeedTimestamp = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static void Apply(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProductCategory>().HasData(
            new ProductCategory { Id = 1, Name = "Electronics", Description = "Phones, computers, TVs and other electronic devices." },
            new ProductCategory { Id = 2, Name = "Clothing", Description = "Apparel and footwear for everyday wear." },
            new ProductCategory { Id = 3, Name = "Home & Garden", Description = "Furniture, decor and tools for the home and garden." }
        );

        modelBuilder.Entity<Product>().HasData(
            new Product { Id = 1, CategoryId = 1, Name = "iPhone 15", Price = 999.00m, StockQuantity = 25, IsActive = true, CreatedAt = SeedTimestamp },
            new Product { Id = 2, CategoryId = 1, Name = "Samsung TV 55\"", Price = 749.99m, StockQuantity = 10, IsActive = true, CreatedAt = SeedTimestamp },
            new Product { Id = 3, CategoryId = 1, Name = "Dell XPS 13 Laptop", Price = 1299.00m, StockQuantity = 0, IsActive = false, CreatedAt = SeedTimestamp },
            new Product { Id = 4, CategoryId = 2, Name = "Nike Shoes", Price = 89.99m, StockQuantity = 50, IsActive = true, CreatedAt = SeedTimestamp },
            new Product { Id = 5, CategoryId = 2, Name = "Levi's 501 Jeans", Price = 59.50m, StockQuantity = 30, IsActive = true, CreatedAt = SeedTimestamp },
            new Product { Id = 6, CategoryId = 3, Name = "Garden Hose 20m", Price = 34.90m, StockQuantity = 15, IsActive = true, CreatedAt = SeedTimestamp }
        );
    }
}
