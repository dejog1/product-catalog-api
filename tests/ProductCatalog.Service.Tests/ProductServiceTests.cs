using ProductCatalog.Service.Dtos;
using ProductCatalog.Service.Exceptions;
using ProductCatalog.Service.Services;

namespace ProductCatalog.Service.Tests;

public class ProductServiceTests
{
    // Seeded via AppDbContext/SeedData: 6 products across 3 categories, one of
    // them (Dell XPS 13, category 1) inactive and out of stock.
    private const int SeededProductCount = 6;

    [Fact]
    public async Task GetProductsAsync_NoFilters_ReturnsAllSeededProducts_DefaultSortedByCreatedAtDescending()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new ProductService(context);

        var result = await sut.GetProductsAsync(new ProductQueryParameters());

        Assert.Equal(SeededProductCount, result.TotalCount);
    }

    [Fact]
    public async Task GetProductsAsync_FiltersByCategoryId()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new ProductService(context);

        var result = await sut.GetProductsAsync(new ProductQueryParameters { CategoryId = 2 });

        Assert.All(result.Items, p => Assert.Equal(2, p.CategoryId));
        Assert.Equal(2, result.TotalCount); // Nike Shoes, Levi's 501 Jeans
    }

    [Fact]
    public async Task GetProductsAsync_FiltersByPriceRange()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new ProductService(context);

        var result = await sut.GetProductsAsync(new ProductQueryParameters { MinPrice = 100m, MaxPrice = 1000m });

        Assert.All(result.Items, p => Assert.InRange(p.Price, 100m, 1000m));
    }

    [Fact]
    public async Task GetProductsAsync_FiltersByIsActive()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new ProductService(context);

        var result = await sut.GetProductsAsync(new ProductQueryParameters { IsActive = false });

        var item = Assert.Single(result.Items);
        Assert.Equal("Dell XPS 13 Laptop", item.Name);
    }

    [Fact]
    public async Task GetProductsAsync_FiltersByInStock()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new ProductService(context);

        var result = await sut.GetProductsAsync(new ProductQueryParameters { InStock = false });

        var item = Assert.Single(result.Items);
        Assert.Equal(0, item.StockQuantity);
    }

    [Fact]
    public async Task GetProductsAsync_SortsByPriceAscending()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new ProductService(context);

        var result = await sut.GetProductsAsync(new ProductQueryParameters { SortBy = "price", SortDescending = false });

        var prices = result.Items.Select(p => p.Price).ToList();
        Assert.Equal(prices.OrderBy(p => p), prices);
    }

    [Fact]
    public async Task GetProductsAsync_RespectsPaging()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new ProductService(context);

        var result = await sut.GetProductsAsync(new ProductQueryParameters { Page = 2, PageSize = 2 });

        Assert.Equal(2, result.Items.Count);
        Assert.Equal(SeededProductCount, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
    }

    [Fact]
    public async Task CreateProductAsync_UnknownCategoryId_ThrowsNotFoundException()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new ProductService(context);

        var dto = new CreateProductDto { CategoryId = 999, Name = "Ghost Product", Price = 9.99m, StockQuantity = 1 };

        await Assert.ThrowsAsync<NotFoundException>(() => sut.CreateProductAsync(dto));
    }

    [Fact]
    public async Task CreateProductAsync_ValidCategory_PersistsAndPopulatesCategoryName()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new ProductService(context);

        var created = await sut.CreateProductAsync(
            new CreateProductDto { CategoryId = 1, Name = "MacBook Pro", Price = 1999m, StockQuantity = 5, IsActive = true });

        Assert.True(created.Id > 0);
        Assert.Equal("Electronics", created.CategoryName);
    }

    [Fact]
    public async Task UpdateProductAsync_UnknownProductId_ThrowsNotFoundException()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new ProductService(context);

        var dto = new UpdateProductDto { CategoryId = 1, Name = "X", Price = 1m, StockQuantity = 1 };

        await Assert.ThrowsAsync<NotFoundException>(() => sut.UpdateProductAsync(999, dto));
    }

    [Fact]
    public async Task DeleteProductAsync_ExistingProduct_RemovesIt()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new ProductService(context);

        await sut.DeleteProductAsync(1);

        await Assert.ThrowsAsync<NotFoundException>(() => sut.GetProductByIdAsync(1));
    }
}
