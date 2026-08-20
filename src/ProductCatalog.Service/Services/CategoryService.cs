using Microsoft.EntityFrameworkCore;
using ProductCatalog.Service.Data;
using ProductCatalog.Service.Dtos;
using ProductCatalog.Service.Entities;
using ProductCatalog.Service.Exceptions;
using ProductCatalog.Service.Mapping;

namespace ProductCatalog.Service.Services;

public class CategoryService : ICategoryService
{
    private readonly AppDbContext _context;

    public CategoryService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<CategoryDto>> GetCategoriesAsync(CategoryQueryParameters queryParameters)
    {
        IQueryable<ProductCategory> query = _context.Categories.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var search = queryParameters.Search.Trim();
            query = query.Where(c => EF.Functions.Like(c.Name, $"%{search}%"));
        }

        // Name is currently the only sortable field for categories; SortBy is
        // accepted for API symmetry with products and future extensibility.
        query = queryParameters.SortDescending ? query.OrderByDescending(c => c.Name) : query.OrderBy(c => c.Name);

        var totalCount = await query.CountAsync();

        var items = await query
            .Skip((queryParameters.Page - 1) * queryParameters.PageSize)
            .Take(queryParameters.PageSize)
            .Select(c => c.ToDto())
            .ToListAsync();

        return new PagedResult<CategoryDto>
        {
            Items = items,
            Page = queryParameters.Page,
            PageSize = queryParameters.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<CategoryDto> GetCategoryByIdAsync(int id)
    {
        var category = await _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new NotFoundException($"Category with id {id} was not found.");

        return category.ToDto();
    }

    public async Task<CategoryDto> CreateCategoryAsync(CreateCategoryDto dto)
    {
        var category = dto.ToEntity();

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        return category.ToDto();
    }

    public async Task UpdateCategoryAsync(int id, UpdateCategoryDto dto)
    {
        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new NotFoundException($"Category with id {id} was not found.");

        dto.ApplyTo(category);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteCategoryAsync(int id)
    {
        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new NotFoundException($"Category with id {id} was not found.");

        var hasProducts = await _context.Products.AnyAsync(p => p.CategoryId == id);
        if (hasProducts)
        {
            throw new ConflictException(
                $"Category with id {id} cannot be deleted because it still has products assigned to it.");
        }

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();
    }
}
