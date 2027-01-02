using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Store.Api.Tests.Support;

namespace Store.Api.Tests.Orders.CreateOrder;

[Collection(PostgresDefinition.Name)]
[Trait("Category", "Docker")]
public class CreateOrderTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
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

    private static async Task<Guid> CreateProductAsync(HttpClient client, string name, decimal price, bool? isActive = null)
    {
        var product = await (await client.PostProductAsync(name, isActive, price)).Content.ReadFromJsonAsync<JsonElement>();
        return product.GetProperty("id").GetGuid();
    }

    private async Task AssertNothingSavedAsync()
    {
        Assert.Equal(0, await _factory.CountOrdersAsync());
        Assert.Equal(0, await _factory.CountOrderLinesAsync());
    }

    private static async Task AssertErrorAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _), $"Expected an error in '{field}'.");
    }

    [Fact]
    public async Task OneLine_Returns201WithTotalLocationAndSavesTheOrder()
    {
        using var client = _factory.CreateClient();
        var a = await CreateProductAsync(client, "A", 10.50m);

        var response = await client.PostOrderAsync((a, 2));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = order.GetProperty("id").GetGuid();
        Assert.Equal($"/orders/{id}", response.Headers.Location?.OriginalString);
        Assert.Equal("Pending", order.GetProperty("status").GetString());
        Assert.Equal(21.00m, order.GetProperty("total").GetDecimal());
        var line = Assert.Single(order.GetProperty("lines").EnumerateArray());
        Assert.Equal(a, line.GetProperty("productId").GetGuid());
        Assert.Equal(2, line.GetProperty("quantity").GetInt32());
        Assert.Equal(10.50m, line.GetProperty("unitPrice").GetDecimal());
        Assert.Equal(1, await _factory.CountOrdersAsync());
        Assert.Equal(1, await _factory.CountOrderLinesAsync());
    }

    [Fact]
    public async Task TwoProducts_SumsTheTotal()
    {
        using var client = _factory.CreateClient();
        var a = await CreateProductAsync(client, "A", 10.50m);
        var b = await CreateProductAsync(client, "B", 3.25m);

        var response = await client.PostOrderAsync((a, 2), (b, 3));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(30.75m, order.GetProperty("total").GetDecimal());
        Assert.Equal(2, order.GetProperty("lines").GetArrayLength());
    }

    [Fact]
    public async Task RepeatedProduct_IsMergedIntoOneLine()
    {
        using var client = _factory.CreateClient();
        var a = await CreateProductAsync(client, "A", 10.50m);

        var response = await client.PostOrderAsync((a, 2), (a, 3));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<JsonElement>();
        var line = Assert.Single(order.GetProperty("lines").EnumerateArray());
        Assert.Equal(5, line.GetProperty("quantity").GetInt32());
        Assert.Equal(1, await _factory.CountOrderLinesAsync());
    }

    [Fact]
    public async Task UnitPrice_IsCopiedAndDoesNotChangeWithTheProductPrice()
    {
        using var client = _factory.CreateClient();
        var a = await CreateProductAsync(client, "A", 10.50m);
        var order = await (await client.PostOrderAsync((a, 2))).Content.ReadFromJsonAsync<JsonElement>();
        var id = order.GetProperty("id").GetGuid();

        await _factory.SetProductPriceAsync(a, 99.00m);

        var line = Assert.Single(await _factory.ReadOrderLinesAsync(id));
        Assert.Equal(10.50m, line.UnitPrice);
        Assert.Equal(21.00m, order.GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task Quantity100_Returns201()
    {
        using var client = _factory.CreateClient();
        var a = await CreateProductAsync(client, "A", 10.50m);

        var response = await client.PostOrderAsync((a, 100));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData(101)]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task QuantityOutOfRange_Returns400OnQuantityAndSavesNothing(int quantity)
    {
        using var client = _factory.CreateClient();
        var a = await CreateProductAsync(client, "A", 10.50m);

        var response = await client.PostOrderAsync((a, quantity));

        await AssertErrorAsync(response, "lines[0].quantity");
        await AssertNothingSavedAsync();
    }

    [Fact]
    public async Task RepeatedProductOver100_Returns400OnLinesAndSavesNothing()
    {
        using var client = _factory.CreateClient();
        var a = await CreateProductAsync(client, "A", 10.50m);

        var response = await client.PostOrderAsync((a, 60), (a, 50));

        await AssertErrorAsync(response, "lines");
        await AssertNothingSavedAsync();
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"lines\":[]}")]
    public async Task MissingOrEmptyLines_Returns400OnLinesAndSavesNothing(string body)
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsync("/orders", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        await AssertErrorAsync(response, "lines");
        await AssertNothingSavedAsync();
    }

    [Fact]
    public async Task EmptyProductId_Returns400OnProductIdAndSavesNothing()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostOrderAsync((Guid.Empty, 1));

        await AssertErrorAsync(response, "lines[0].productId");
        await AssertNothingSavedAsync();
    }

    [Fact]
    public async Task UnknownProduct_Returns400OnProductIdAndSavesNothing()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostOrderAsync((Guid.NewGuid(), 1));

        await AssertErrorAsync(response, "lines[0].productId");
        await AssertNothingSavedAsync();
    }

    [Fact]
    public async Task InactiveProduct_Returns400OnProductIdAndSavesNothing()
    {
        using var client = _factory.CreateClient();
        var inactive = await CreateProductAsync(client, "Inactivo", 10.50m, isActive: false);

        var response = await client.PostOrderAsync((inactive, 1));

        await AssertErrorAsync(response, "lines[0].productId");
        await AssertNothingSavedAsync();
    }

    [Fact]
    public async Task ValidAndInactiveProduct_Returns400AndSavesNothing()
    {
        using var client = _factory.CreateClient();
        var a = await CreateProductAsync(client, "A", 10.50m);
        var inactive = await CreateProductAsync(client, "Inactivo", 5m, isActive: false);

        var response = await client.PostOrderAsync((a, 1), (inactive, 1));

        await AssertErrorAsync(response, "lines[1].productId");
        await AssertNothingSavedAsync();
    }
}

[Collection(PostgresDefinition.Name)]
[Trait("Category", "Docker")]
public class CreateOrderFlagTests(PostgresFixture postgres)
{
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task FlagOffOrMissing_Returns404AndSavesNothing(bool? flag)
    {
        await using var factory = new ApiFactory(postgres.ConnectionString, orders: flag);
        await factory.ResetOrdersAsync();
        await factory.ResetAsync();
        using var client = factory.CreateClient();
        var product = await (await client.PostProductAsync("A")).Content.ReadFromJsonAsync<JsonElement>();

        var response = await client.PostOrderAsync((product.GetProperty("id").GetGuid(), 1));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, await factory.CountOrdersAsync());
        Assert.Equal(0, await factory.CountOrderLinesAsync());
    }
}
