using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Store.Api.Tests.Support;

namespace Store.Api.Tests.Products.GetProduct;

[Collection(PostgresDefinition.Name)]
[Trait("Category", "Docker")]
public class GetProductTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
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
    public async Task UnknownId_Returns404()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync($"/products/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task InactiveProduct_IsReturnedWithIsActiveFalse()
    {
        using var client = _factory.CreateClient();
        var created = await (await client.PostProductAsync("Camisa", isActive: false)).Content.ReadFromJsonAsync<JsonElement>();

        var response = await client.GetAsync($"/products/{created.GetProperty("id").GetGuid()}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var product = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(product.GetProperty("isActive").GetBoolean());
    }
}

[Collection(PostgresDefinition.Name)]
[Trait("Category", "Docker")]
public class GetProductFlagTests(PostgresFixture postgres)
{
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task FlagOffOrMissing_Returns404EvenForAnExistingProduct(bool? flag)
    {
        await using var on = new ApiFactory(postgres.ConnectionString);
        await on.ResetAsync();
        using var onClient = on.CreateClient();
        var created = await (await onClient.PostProductAsync("Camisa")).Content.ReadFromJsonAsync<JsonElement>();
        await using var factory = new ApiFactory(postgres.ConnectionString, flag);
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"/products/{created.GetProperty("id").GetGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
