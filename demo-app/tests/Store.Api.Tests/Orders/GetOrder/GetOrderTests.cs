using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Store.Api.Tests.Support;

namespace Store.Api.Tests.Orders.GetOrder;

[Collection(PostgresDefinition.Name)]
[Trait("Category", "Docker")]
public class GetOrderTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
{
    private readonly ApiFactory _factory = new(postgres.ConnectionString);

    public async Task InitializeAsync()
    {
        await _factory.ResetOrdersAsync();
        await _factory.ResetAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }

    private static async Task<Guid> CreateProductAsync(HttpClient client, string name, decimal price)
    {
        var product = await (await client.PostProductAsync(name, price: price)).Content.ReadFromJsonAsync<JsonElement>();
        return product.GetProperty("id").GetGuid();
    }

    private static async Task<Guid> CreateOrderAsync(HttpClient client, Guid a, Guid b)
    {
        var order = await (await client.PostOrderAsync((a, 2), (b, 3))).Content.ReadFromJsonAsync<JsonElement>();
        return order.GetProperty("id").GetGuid();
    }

    private static void AssertDetail(JsonElement order, Guid id, Guid a, Guid b)
    {
        Assert.Equal(id, order.GetProperty("id").GetGuid());
        Assert.Equal("Pending", order.GetProperty("status").GetString());
        Assert.Equal(30.75m, order.GetProperty("total").GetDecimal());
        var lines = order.GetProperty("lines").EnumerateArray()
            .Select(l => (l.GetProperty("productId").GetGuid(), l.GetProperty("quantity").GetInt32(), l.GetProperty("unitPrice").GetDecimal()))
            .OrderBy(l => l.Item1)
            .ToList();
        var expected = new List<(Guid, int, decimal)> { (a, 2, 10.50m), (b, 3, 3.25m) }.OrderBy(l => l.Item1).ToList();
        Assert.Equal(expected, lines);
    }

    [Fact]
    public async Task ExistingOrder_Returns200WithTheFullDetail()
    {
        using var client = _factory.CreateClient();
        var a = await CreateProductAsync(client, "A", 10.50m);
        var b = await CreateProductAsync(client, "B", 3.25m);
        var id = await CreateOrderAsync(client, a, b);

        var response = await client.GetOrderAsync(id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertDetail(await response.Content.ReadFromJsonAsync<JsonElement>(), id, a, b);
    }

    [Fact]
    public async Task AfterTheProductPriceChanges_ReturnsTheOriginalUnitPriceAndTotal()
    {
        using var client = _factory.CreateClient();
        var a = await CreateProductAsync(client, "A", 10.50m);
        var b = await CreateProductAsync(client, "B", 3.25m);
        var id = await CreateOrderAsync(client, a, b);

        await _factory.SetProductPriceAsync(a, 99.00m);

        var response = await client.GetOrderAsync(id);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertDetail(await response.Content.ReadFromJsonAsync<JsonElement>(), id, a, b);
    }

    [Fact]
    public async Task UnknownId_Returns404()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetOrderAsync(Guid.NewGuid());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

[Collection(PostgresDefinition.Name)]
[Trait("Category", "Docker")]
public class GetOrderFlagTests(PostgresFixture postgres)
{
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task FlagOffOrMissing_Returns404EvenForAnExistingOrder(bool? flag)
    {
        await using var on = new ApiFactory(postgres.ConnectionString);
        await on.ResetOrdersAsync();
        await on.ResetAsync();
        using var onClient = on.CreateClient();
        var product = await (await onClient.PostProductAsync("A")).Content.ReadFromJsonAsync<JsonElement>();
        var order = await (await onClient.PostOrderAsync((product.GetProperty("id").GetGuid(), 1))).Content.ReadFromJsonAsync<JsonElement>();
        await using var factory = new ApiFactory(postgres.ConnectionString, orders: flag);
        using var client = factory.CreateClient();

        var response = await client.GetOrderAsync(order.GetProperty("id").GetGuid());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
