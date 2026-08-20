using ProductCatalog.Service.Dtos;
using ProductCatalog.Service.Exceptions;
using ProductCatalog.Service.Services;

namespace ProductCatalog.Service.Tests;

public class CategoryServiceTests
{
    // AppDbContext seeds 3 categories (Electronics, Clothing, Home & Garden) and
    // 6 products via HasData, which EF Core also applies to a fresh InMemory DB.
    private const int SeededCategoryCount = 3;

    [Fact]
    public async Task GetCategoriesAsync_ReturnsSeededCategories_SortedByNameAscendingByDefault()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new CategoryService(context);

        var result = await sut.GetCategoriesAsync(new CategoryQueryParameters());

        Assert.Equal(SeededCategoryCount, result.TotalCount);
        Assert.Equal(new[] { "Clothing", "Electronics", "Home & Garden" }, result.Items.Select(c => c.Name));
    }

    [Fact]
    public async Task GetCategoriesAsync_FiltersBySearchTerm_CaseInsensitive()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new CategoryService(context);

        var result = await sut.GetCategoriesAsync(new CategoryQueryParameters { Search = "elect" });

        var item = Assert.Single(result.Items);
        Assert.Equal("Electronics", item.Name);
    }

    [Fact]
    public async Task GetCategoryByIdAsync_UnknownId_ThrowsNotFoundException()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new CategoryService(context);

        await Assert.ThrowsAsync<NotFoundException>(() => sut.GetCategoryByIdAsync(999));
    }

    [Fact]
    public async Task CreateCategoryAsync_PersistsCategory_AndReturnsDtoWithGeneratedId()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new CategoryService(context);

        var created = await sut.CreateCategoryAsync(new CreateCategoryDto { Name = "Sports", Description = "Sports gear" });

        Assert.True(created.Id > 0);
        var fetched = await sut.GetCategoryByIdAsync(created.Id);
        Assert.Equal("Sports", fetched.Name);
    }

    [Fact]
    public async Task UpdateCategoryAsync_UnknownId_ThrowsNotFoundException()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new CategoryService(context);

        await Assert.ThrowsAsync<NotFoundException>(
            () => sut.UpdateCategoryAsync(999, new UpdateCategoryDto { Name = "X" }));
    }

    [Fact]
    public async Task UpdateCategoryAsync_ExistingId_AppliesChanges()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new CategoryService(context);

        await sut.UpdateCategoryAsync(1, new UpdateCategoryDto { Name = "Consumer Electronics", Description = "Updated" });

        var fetched = await sut.GetCategoryByIdAsync(1);
        Assert.Equal("Consumer Electronics", fetched.Name);
        Assert.Equal("Updated", fetched.Description);
    }

    [Fact]
    public async Task DeleteCategoryAsync_CategoryWithProducts_ThrowsConflictException()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new CategoryService(context);

        // Category 1 (Electronics) has seeded products.
        await Assert.ThrowsAsync<ConflictException>(() => sut.DeleteCategoryAsync(1));
    }

    [Fact]
    public async Task DeleteCategoryAsync_CategoryWithoutProducts_RemovesIt()
    {
        await using var context = TestDbContextFactory.Create();
        var sut = new CategoryService(context);
        var created = await sut.CreateCategoryAsync(new CreateCategoryDto { Name = "Empty Category" });

        await sut.DeleteCategoryAsync(created.Id);

        await Assert.ThrowsAsync<NotFoundException>(() => sut.GetCategoryByIdAsync(created.Id));
    }
}
