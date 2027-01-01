using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Store.Api.Tests.Support;

namespace Store.Api.Tests.Products.CreateProduct;

[Collection(PostgresDefinition.Name)]
[Trait("Category", "Docker")]
public class CreateProductTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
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
    public async Task ValidPost_Returns201WithLocationAndGetReturnsTheSameData()
    {
        using var client = _factory.CreateClient();
        var categoryId = SeedCategories.Ropa;

        var response = await client.PostAsJsonAsync("/products", new { name = "Camisa", description = "Algodón", price = 199.90m, categoryId, isActive = false });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetGuid();
        Assert.Equal($"/products/{id}", response.Headers.Location?.OriginalString);
        var fetched = await client.GetFromJsonAsync<JsonElement>(response.Headers.Location);
        Assert.Equal(created.ToString(), fetched.ToString());
        Assert.Equal("Camisa", fetched.GetProperty("name").GetString());
        Assert.Equal("Algodón", fetched.GetProperty("description").GetString());
        Assert.Equal(199.90m, fetched.GetProperty("price").GetDecimal());
        Assert.Equal(categoryId, fetched.GetProperty("categoryId").GetGuid());
        Assert.False(fetched.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task CategoryCreatedWithPostCategories_Returns201()
    {
        using var client = _factory.CreateClient();
        var category = await (await client.PostCategoryAsync("Hogar")).Content.ReadFromJsonAsync<JsonElement>();

        var response = await client.PostAsJsonAsync("/products", new { name = "Sartén", price = 10m, categoryId = category.GetProperty("id").GetGuid() });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        await _factory.ResetCategoriesAsync();
    }

    [Fact]
    public async Task CategoryThatDoesNotExist_Returns400OnCategoryIdAndStoresNothing()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/products", new { name = "Sartén", price = 10m, categoryId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty("categoryId", out _));
        Assert.Equal(0, await _factory.CountProductsAsync());
    }

    [Fact]
    public async Task PostWithoutIsActive_CreatesAnActiveProduct()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostProductAsync("Camisa");

        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(created.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task PostWithSurroundingSpaces_StoresAndReturnsTheTrimmedName()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostProductAsync("  Camisa  ");

        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Camisa", created.GetProperty("name").GetString());
    }

    [Fact]
    public async Task PostWithMaximumLengths_Returns201()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostProductAsync(new string('a', 200), description: new string('d', 2000));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(InvalidBodies))]
    public async Task InvalidPost_Returns400WithTheFieldErrorAndStoresNothing(string field, Dictionary<string, object?> body)
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/products", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _), $"Expected an error for '{field}'.");
        Assert.Equal(0, await _factory.CountProductsAsync());
    }

    public static TheoryData<string, Dictionary<string, object?>> InvalidBodies() => new()
    {
        { "name", Body(name: "") },
        { "name", Body(name: "   ") },
        { "name", Body(name: new string('a', 201)) },
        { "description", Body(description: new string('d', 2001)) },
        { "price", Body(price: 0m) },
        { "price", Body(price: -1m) },
        { "price", Body(price: 1.234m) },
        { "categoryId", Body(categoryId: Guid.Empty) },
        { "categoryId", Body(includeCategory: false) },
    };

    private static Dictionary<string, object?> Body(
        string name = "Camisa",
        string? description = null,
        decimal price = 10m,
        Guid? categoryId = null,
        bool includeCategory = true)
    {
        var body = new Dictionary<string, object?> { ["name"] = name, ["description"] = description, ["price"] = price };
        if (includeCategory)
        {
            body["categoryId"] = categoryId ?? Guid.NewGuid();
        }

        return body;
    }

    [Theory]
    [InlineData("Camión")]
    [InlineData("camión")]
    [InlineData("CAMION")]
    [InlineData("Camion")]
    [InlineData(" camion ")]
    public async Task RepeatedName_Returns409ProblemJsonAndKeepsOneRow(string name)
    {
        using var client = _factory.CreateClient();
        await client.PostProductAsync("Camión");

        var response = await client.PostProductAsync(name);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(1, await _factory.CountProductsAsync());
    }

    [Fact]
    public async Task EnyeIsNotTreatedAsN()
    {
        using var client = _factory.CreateClient();
        await client.PostProductAsync("Año");

        var response = await client.PostProductAsync("Ano");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task NameOfAnInactiveProduct_Returns409()
    {
        using var client = _factory.CreateClient();
        await client.PostProductAsync("Camisa", isActive: false);

        var response = await client.PostProductAsync("Camisa");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task SimultaneousPostsWithTheSameName_OneCreatesTheOtherConflicts()
    {
        using var client = _factory.CreateClient();

        var responses = await Task.WhenAll(client.PostProductAsync("Camión"), client.PostProductAsync("camion"));

        var statuses = responses.Select(r => r.StatusCode).Order().ToArray();
        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], statuses);
        Assert.Equal(1, await _factory.CountProductsAsync());
    }
}

[Collection(PostgresDefinition.Name)]
[Trait("Category", "Docker")]
public class CreateProductFlagTests(PostgresFixture postgres)
{
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task FlagOffOrMissing_Returns404AndStoresNothing(bool? flag)
    {
        await using var factory = new ApiFactory(postgres.ConnectionString, flag);
        await factory.ResetAsync();
        using var client = factory.CreateClient();

        var response = await client.PostProductAsync("Camisa");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, await factory.CountProductsAsync());
    }
}
