IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);

IResourceBuilder<PostgresServerResource> postgres = builder.AddPostgres("postgres");
IResourceBuilder<PostgresDatabaseResource> apiDb = postgres.AddDatabase("api");

// Temporary flag (owner: the human). Off by default; locally: dotnet user-secrets set Parameters:product-catalog-enabled true
IResourceBuilder<ParameterResource> productCatalogEnabled = builder.AddParameter("product-catalog-enabled", "false");

builder.AddDotnetProject("store-api", "../Store.Api")
    .WithReference(apiDb)
    .WaitFor(apiDb)
    .WithEnvironment("FeatureManagement__ProductCatalog", productCatalogEnabled);

builder.Build().Run();
