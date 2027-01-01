IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);

IResourceBuilder<PostgresServerResource> postgres = builder.AddPostgres("postgres-server");
IResourceBuilder<PostgresDatabaseResource> apiDb = postgres.AddDatabase("store-database");

// Temporary flag (owner: the human). Off by default; locally: dotnet user-secrets set Parameters:product-catalog-enabled true
// AddParameter(name, value) uses a literal and ignores configuration, so the user secret is read explicitly.
string productCatalogValue = builder.Configuration["Parameters:product-catalog-enabled"] ?? "false";
IResourceBuilder<ParameterResource> productCatalogEnabled = builder.AddParameter("product-catalog-enabled", productCatalogValue);

builder.AddDotnetProject("store-api", "../Store.Api")
    .WithReference(apiDb)
    .WaitFor(apiDb)
    .WithEnvironment("FeatureManagement__ProductCatalog", productCatalogEnabled);

builder.Build().Run();
