using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Store.Api.Tests.Support;

namespace Store.Api.Tests.Categories.ListCategories;

[Collection(PostgresDefinition.Name)]
[Trait("Category", "Docker")]
public class ListCategoriesTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
{
    private readonly ApiFactory _factory = new(postgres.ConnectionString);

    public async Task InitializeAsync() => await _factory.ResetCategoriesAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task OnlySeeds_Returns3ItemsOrderedByNameWithFixedIds()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetFromJsonAsync<JsonElement>("/categories");

        var items = response.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal(["Electrónica", "Juguetes", "Ropa"], items.Select(i => i.GetProperty("name").GetString()));
        Assert.Equal([SeedCategories.Electronica, SeedCategories.Juguetes, SeedCategories.Ropa], items.Select(i => i.GetProperty("id").GetGuid()));
    }

    [Fact]
    public async Task AfterCreatingTwo_Returns5ItemsOrderedByName()
    {
        using var client = _factory.CreateClient();
        await client.PostCategoryAsync("Zapatos");
        await client.PostCategoryAsync("Accesorios");

        var response = await client.GetFromJsonAsync<JsonElement>("/categories");

        string[] names = response.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("name").GetString()!).ToArray();
        Assert.Equal(["Accesorios", "Electrónica", "Juguetes", "Ropa", "Zapatos"], names);
    }
}

[Collection(PostgresDefinition.Name)]
[Trait("Category", "Docker")]
public class ListCategoriesFlagTests(PostgresFixture postgres)
{
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task FlagOffOrMissing_Returns404(bool? flag)
    {
        await using var factory = new ApiFactory(postgres.ConnectionString, flag);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/categories");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
