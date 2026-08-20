using ProductCatalog.Service.Dtos;

namespace ProductCatalog.Service.Services;

public interface IProductService
{
    Task<PagedResult<ProductDto>> GetProductsAsync(ProductQueryParameters queryParameters);

    Task<ProductDto> GetProductByIdAsync(int id);

    Task<ProductDto> CreateProductAsync(CreateProductDto dto);

    Task UpdateProductAsync(int id, UpdateProductDto dto);

    Task DeleteProductAsync(int id);
}
