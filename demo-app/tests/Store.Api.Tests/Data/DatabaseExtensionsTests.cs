using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Store.Api.Data;

namespace Store.Api.Tests.Data;

public class DatabaseExtensionsTests
{
    [Fact]
    public void AddStoreDatabase_ResolvesContextUsingNpgsql()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:storedb"] = "Host=localhost;Database=store;Username=u;Password=p"
            })
            .Build();
        var services = new ServiceCollection().AddStoreDatabase(configuration);

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<StoreDbContext>();

        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", context.Database.ProviderName);
    }

    [Fact]
    public void AddStoreDatabase_WithoutConnectionString_Throws()
    {
        var configuration = new ConfigurationBuilder().Build();

        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddStoreDatabase(configuration));
    }
}
