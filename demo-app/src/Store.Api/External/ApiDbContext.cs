using Microsoft.EntityFrameworkCore;

namespace Store.Api.External;

internal sealed class ApiDbContext(DbContextOptions<ApiDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    public DbSet<Category> Categories => Set<Category>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(product =>
        {
            product.ToTable("products");
            product.HasKey(p => p.Id);
            product.Property(p => p.Id).HasColumnName("id");
            product.Property(p => p.Name).HasColumnName("name").HasMaxLength(200);
            product.Property(p => p.NormalizedName).HasColumnName("normalized_name").HasMaxLength(200);
            product.Property(p => p.Description).HasColumnName("description").HasMaxLength(2000);
            product.Property(p => p.Price).HasColumnName("price").HasPrecision(18, 2);
            product.Property(p => p.CategoryId).HasColumnName("category_id");
            product.Property(p => p.IsActive).HasColumnName("is_active");
            product.HasIndex(p => p.NormalizedName).IsUnique();
        });

        modelBuilder.Entity<Category>(category =>
        {
            category.ToTable("categories");
            category.HasKey(c => c.Id);
            category.Property(c => c.Id).HasColumnName("id");
            category.Property(c => c.Name).HasColumnName("name").HasMaxLength(50);
            category.Property(c => c.NormalizedName).HasColumnName("normalized_name").HasMaxLength(50);
            category.HasIndex(c => c.NormalizedName).IsUnique();
        });
    }
}
