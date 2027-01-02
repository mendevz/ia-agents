using Microsoft.EntityFrameworkCore;
using Microsoft.FeatureManagement;
using Microsoft.FeatureManagement.AspNetCore;
using Store.Api.Categories.CreateCategory;
using Store.Api.Categories.ListCategories;
using Store.Api.External;
using Store.Api.Orders.CreateOrder;
using Store.Api.Orders.GetOrder;
using Store.Api.Products.CreateProduct;
using Store.Api.Products.GetProduct;
using Store.Api.Products.ListProducts;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddFeatureManagement();
// Scoped (the AddDbContext default): one DbContext per request, so concurrent requests never share it.
builder.Services.AddDbContext<ApiDbContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("store-database")));

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<ApiDbContext>().Database.Migrate();
}

app.UseHttpsRedirection();

RouteGroupBuilder products = app.MapGroup("/products");
products.WithFeatureGate("ProductCatalog");
products.MapCreateProduct();
products.MapGetProduct();
products.MapListProducts();

RouteGroupBuilder categories = app.MapGroup("/categories");
categories.WithFeatureGate("ProductCatalog");
categories.MapCreateCategory();
categories.MapListCategories();

RouteGroupBuilder orders = app.MapGroup("/orders");
orders.WithFeatureGate("Orders");
orders.MapCreateOrder();
orders.MapGetOrder();

app.Run();

public partial class Program;
