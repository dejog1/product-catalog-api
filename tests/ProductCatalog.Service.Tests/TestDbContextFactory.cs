using Microsoft.EntityFrameworkCore;
using ProductCatalog.Service.Data;

namespace ProductCatalog.Service.Tests;

/// <summary>
/// Each test gets its own uniquely-named InMemory database, so tests never
/// see state left behind by another test running in parallel.
/// </summary>
public static class TestDbContextFactory
{
    public static AppDbContext Create()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new AppDbContext(options);
        // EnsureCreated is what actually applies the model's HasData seed for
        // the InMemory provider (there's no migration pipeline to do it here).
        context.Database.EnsureCreated();
        return context;
    }
}
