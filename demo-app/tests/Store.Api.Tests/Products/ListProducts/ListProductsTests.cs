using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Store.Api.Tests.Support;

namespace Store.Api.Tests.Products.ListProducts;

[Collection(PostgresDefinition.Name)]
[Trait("Category", "Docker")]
public class ListProductsTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
{
    private readonly ApiFactory _factory = new(postgres.ConnectionString);

    public async Task InitializeAsync() => await _factory.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task EmptyDatabase_Returns200WithNoItems()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/products");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, body.GetProperty("items").GetArrayLength());
        Assert.Equal(0, body.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Products_AreOrderedByName()
    {
        using var client = _factory.CreateClient();
        foreach (string? name in new[] { "C", "A", "B" })
        {
            await client.PostProductAsync(name);
        }

        var body = await client.GetFromJsonAsync<JsonElement>("/products");

        string[] names = body.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("name").ToString()).ToArray();
        Assert.Equal(["A", "B", "C"], names);
    }

    [Fact]
    public async Task SecondPageOfTwo_ReturnsTheRemainingProductAndTheTotal()
    {
        using var client = _factory.CreateClient();
        foreach (string? name in new[] { "A", "B", "C" })
        {
            await client.PostProductAsync(name);
        }

        var body = await client.GetFromJsonAsync<JsonElement>("/products?pageSize=2&page=2");

        Assert.Equal(1, body.GetProperty("items").GetArrayLength());
        Assert.Equal(3, body.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task WithoutParameters_UsesPage1AndPageSize20()
    {
        using var client = _factory.CreateClient();

        var body = await client.GetFromJsonAsync<JsonElement>("/products");

        Assert.Equal(1, body.GetProperty("page").GetInt32());
        Assert.Equal(20, body.GetProperty("pageSize").GetInt32());
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    public async Task OutOfRangeParameters_Return400(string query)
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync($"/products?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task InactiveProduct_AppearsWithIsActiveFalse()
    {
        using var client = _factory.CreateClient();
        await client.PostProductAsync("Camisa", isActive: false);

        var body = await client.GetFromJsonAsync<JsonElement>("/products");

        var item = Assert.Single(body.GetProperty("items").EnumerateArray());
        Assert.False(item.GetProperty("isActive").GetBoolean());
    }
}

[Collection(PostgresDefinition.Name)]
[Trait("Category", "Docker")]
public class ListProductsFlagTests(PostgresFixture postgres)
{
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task FlagOffOrMissing_Returns404(bool? flag)
    {
        await using var factory = new ApiFactory(postgres.ConnectionString, flag);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/products");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
