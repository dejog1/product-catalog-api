using ProductCatalog.Service.Dtos;

namespace ProductCatalog.Service.Services;

public interface ICategoryService
{
    Task<PagedResult<CategoryDto>> GetCategoriesAsync(CategoryQueryParameters queryParameters);

    Task<CategoryDto> GetCategoryByIdAsync(int id);

    Task<CategoryDto> CreateCategoryAsync(CreateCategoryDto dto);

    Task UpdateCategoryAsync(int id, UpdateCategoryDto dto);

    Task DeleteCategoryAsync(int id);
}
