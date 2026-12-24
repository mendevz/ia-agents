using Microsoft.EntityFrameworkCore;

namespace Store.Api.Data;

public static class DatabaseExtensions
{
    public const string ConnectionName = "storedb";

    public static IServiceCollection AddStoreDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionName)
            ?? throw new InvalidOperationException($"Missing connection string '{ConnectionName}'.");

        services.AddDbContext<StoreDbContext>(options => options.UseNpgsql(connectionString));
        return services;
    }
}
