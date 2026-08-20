using ProductCatalog.Service.Dtos;
using ProductCatalog.Service.Entities;

namespace ProductCatalog.Service.Mapping;

/// <summary>
/// Manual entity/DTO mapping via extension methods. No AutoMapper: for a model
/// this small, explicit mapping is easier to read, debug and reason about,
/// and it keeps the "how does data get to the wire" question one click away.
/// </summary>
public static class MappingExtensions
{
    public static CategoryDto ToDto(this ProductCategory category) => new()
    {
        Id = category.Id,
        Name = category.Name,
        Description = category.Description
    };

    public static ProductCategory ToEntity(this CreateCategoryDto dto) => new()
    {
        Name = dto.Name,
        Description = dto.Description
    };

    public static void ApplyTo(this UpdateCategoryDto dto, ProductCategory category)
    {
        category.Name = dto.Name;
        category.Description = dto.Description;
    }

    public static ProductDto ToDto(this Product product) => new()
    {
        Id = product.Id,
        CategoryId = product.CategoryId,
        CategoryName = product.Category?.Name ?? string.Empty,
        Name = product.Name,
        Price = product.Price,
        StockQuantity = product.StockQuantity,
        IsActive = product.IsActive,
        CreatedAt = product.CreatedAt
    };

    public static Product ToEntity(this CreateProductDto dto) => new()
    {
        CategoryId = dto.CategoryId,
        Name = dto.Name,
        Price = dto.Price,
        StockQuantity = dto.StockQuantity,
        IsActive = dto.IsActive,
        CreatedAt = DateTime.UtcNow
    };

    public static void ApplyTo(this UpdateProductDto dto, Product product)
    {
        product.CategoryId = dto.CategoryId;
        product.Name = dto.Name;
        product.Price = dto.Price;
        product.StockQuantity = dto.StockQuantity;
        product.IsActive = dto.IsActive;
    }
}
