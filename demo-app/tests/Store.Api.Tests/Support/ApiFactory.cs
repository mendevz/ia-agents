using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Store.Api.External;

namespace Store.Api.Tests.Support;

public sealed class ApiFactory(string connectionString, bool? productCatalog = true, bool? orders = true) : WebApplicationFactory<Program>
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
                ["FeatureManagement:Orders"] = orders?.ToString(),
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

    public async Task ResetOrdersAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        await db.Database.ExecuteSqlRawAsync("TRUNCATE TABLE order_lines, orders");
    }

    public async Task<int> CountOrdersAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        return await db.Orders.CountAsync();
    }

    public async Task<int> CountOrderLinesAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        return await db.OrderLines.CountAsync();
    }

    public async Task<List<(Guid ProductId, int Quantity, decimal UnitPrice)>> ReadOrderLinesAsync(Guid orderId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        var lines = await db.OrderLines.Where(l => l.OrderId == orderId).ToListAsync();
        return [.. lines.Select(l => (l.ProductId, l.Quantity, l.UnitPrice))];
    }

    public async Task SetProductPriceAsync(Guid productId, decimal price)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
        await db.Database.ExecuteSqlRawAsync("UPDATE products SET price = {0} WHERE id = {1}", price, productId);
    }
}
