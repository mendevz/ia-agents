using Store.Api.Orders;
using Store.Api.Version;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSingleton<IOrderStore>(_ => new OrderCatalog(new InMemoryOrderStore(FakeOrders.Data)));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapVersion();
app.MapGetOrder();
app.MapCreateOrder();

app.Run();

