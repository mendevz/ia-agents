using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Store.Api.External;

namespace Store.Api.Tests.Support;

public sealed class ApiFactory(string connectionString, bool? productCatalog = true) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not "Development": the API only applies migrations there, and the tests apply them themselves.
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:store-database"] = connectionString,
                ["FeatureManagement:ProductCatalog"] = productCatalog?.ToString(),
            });
        });
    }

    public async Task ResetAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        await db.Database.ExecuteSqlRawAsync("TRUNCATE TABLE products");
    }

    public async Task ResetCategoriesAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        await db.Database.ExecuteSqlRawAsync("DELETE FROM categories WHERE id NOT IN ({0}, {1}, {2})", SeedCategories.Ropa, SeedCategories.Juguetes, SeedCategories.Electronica);
    }

    public async Task<int> CountNonSeedCategoriesAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        return await db.Categories.CountAsync(c => c.Id != SeedCategories.Ropa && c.Id != SeedCategories.Juguetes && c.Id != SeedCategories.Electronica);
    }

    public async Task<int> CountProductsAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        return await db.Products.CountAsync();
    }
}
