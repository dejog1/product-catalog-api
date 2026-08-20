using Microsoft.EntityFrameworkCore;
using ProductCatalog.Service.Data;
using ProductCatalog.Service.Dtos;
using ProductCatalog.Service.Entities;
using ProductCatalog.Service.Exceptions;
using ProductCatalog.Service.Mapping;

namespace ProductCatalog.Service.Services;

public class ProductService : IProductService
{
    private readonly AppDbContext _context;

    public ProductService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<ProductDto>> GetProductsAsync(ProductQueryParameters queryParameters)
    {
        IQueryable<Product> query = _context.Products.AsNoTracking().Include(p => p.Category);

        if (queryParameters.CategoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == queryParameters.CategoryId.Value);
        }

        if (queryParameters.MinPrice.HasValue)
        {
            query = query.Where(p => p.Price >= queryParameters.MinPrice.Value);
        }

        if (queryParameters.MaxPrice.HasValue)
        {
            query = query.Where(p => p.Price <= queryParameters.MaxPrice.Value);
        }

        if (queryParameters.IsActive.HasValue)
        {
            query = query.Where(p => p.IsActive == queryParameters.IsActive.Value);
        }

        if (queryParameters.InStock.HasValue)
        {
            query = queryParameters.InStock.Value
                ? query.Where(p => p.StockQuantity > 0)
                : query.Where(p => p.StockQuantity == 0);
        }

        query = queryParameters.SortBy?.ToLowerInvariant() switch
        {
            "price" => queryParameters.SortDescending ? query.OrderByDescending(p => p.Price) : query.OrderBy(p => p.Price),
            "name" => queryParameters.SortDescending ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name),
            "createdat" => queryParameters.SortDescending ? query.OrderByDescending(p => p.CreatedAt) : query.OrderBy(p => p.CreatedAt),
            _ => query.OrderByDescending(p => p.CreatedAt)
        };

        var totalCount = await query.CountAsync();

        var items = await query
            .Skip((queryParameters.Page - 1) * queryParameters.PageSize)
            .Take(queryParameters.PageSize)
            .Select(p => p.ToDto())
            .ToListAsync();

        return new PagedResult<ProductDto>
        {
            Items = items,
            Page = queryParameters.Page,
            PageSize = queryParameters.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<ProductDto> GetProductByIdAsync(int id)
    {
        var product = await _context.Products.AsNoTracking()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NotFoundException($"Product with id {id} was not found.");

        return product.ToDto();
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductDto dto)
    {
        await EnsureCategoryExistsAsync(dto.CategoryId);

        var product = dto.ToEntity();

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Reload with the category included so the returned DTO has CategoryName populated.
        await _context.Entry(product).Reference(p => p.Category).LoadAsync();

        return product.ToDto();
    }

    public async Task UpdateProductAsync(int id, UpdateProductDto dto)
    {
        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NotFoundException($"Product with id {id} was not found.");

        await EnsureCategoryExistsAsync(dto.CategoryId);

        dto.ApplyTo(product);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteProductAsync(int id)
    {
        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NotFoundException($"Product with id {id} was not found.");

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();
    }

    private async Task EnsureCategoryExistsAsync(int categoryId)
    {
        var exists = await _context.Categories.AnyAsync(c => c.Id == categoryId);
        if (!exists)
        {
            throw new NotFoundException($"Category with id {categoryId} was not found.");
        }
    }
}
