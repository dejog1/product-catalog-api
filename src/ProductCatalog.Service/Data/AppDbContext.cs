using Microsoft.EntityFrameworkCore;
using ProductCatalog.Service.Entities;

namespace ProductCatalog.Service.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<ProductCategory> Categories => Set<ProductCategory>();

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Product>()
            .HasIndex(p => p.CategoryId);

        // SQLite has no native decimal type and EF Core's SQLite provider refuses
        // to translate ORDER BY over decimal columns (it would sort as text and
        // give wrong results). Storing Price as double keeps sorting/filtering
        // correct in SQL; precision is more than sufficient for catalog prices.
        modelBuilder.Entity<Product>()
            .Property(p => p.Price)
            .HasConversion<double>();

        SeedData.Apply(modelBuilder);
    }
}
