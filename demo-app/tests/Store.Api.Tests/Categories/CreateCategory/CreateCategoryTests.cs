using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Store.Api.Tests.Support;

namespace Store.Api.Tests.Categories.CreateCategory;

[Collection(PostgresDefinition.Name)]
[Trait("Category", "Docker")]
public class CreateCategoryTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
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
    public async Task ValidPost_Returns201WithIdAndNameAndAppearsInTheList()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostCategoryAsync("Hogar");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Null(response.Headers.Location);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Hogar", created.GetProperty("name").GetString());
        var id = created.GetProperty("id").GetGuid();
        var list = await client.GetFromJsonAsync<JsonElement>("/categories");
        Assert.Contains(list.GetProperty("items").EnumerateArray(), i => i.GetProperty("id").GetGuid() == id);
    }

    [Fact]
    public async Task PostWithSurroundingSpaces_StoresAndReturnsTheTrimmedName()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostCategoryAsync("  Hogar  ");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Hogar", created.GetProperty("name").GetString());
    }

    [Theory]
    [InlineData("Baño")]
    [InlineData("Pingüino")]
    public async Task NameWithAccentsOrEnye_Returns201(string name)
    {
        using var client = _factory.CreateClient();

        var response = await client.PostCategoryAsync(name);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task FiftyLetters_Returns201()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostCategoryAsync(new string('a', 50));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Ropa Niño")]
    [InlineData("Ropa-Niño")]
    [InlineData("Ropa1")]
    [InlineData("Ropa!")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task InvalidName_Returns400OnNameAndStoresNothing(string name)
    {
        using var client = _factory.CreateClient();

        var response = await client.PostCategoryAsync(name);

        await AssertNameErrorAsync(response);
        Assert.Equal(0, await _factory.CountNonSeedCategoriesAsync());
    }

    [Fact]
    public async Task MissingName_Returns400OnNameAndStoresNothing()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/categories", new { });

        await AssertNameErrorAsync(response);
        Assert.Equal(0, await _factory.CountNonSeedCategoriesAsync());
    }

    [Theory]
    [InlineData("hogar")]
    [InlineData("HOGAR")]
    [InlineData(" hogar ")]
    public async Task RepeatedName_Returns409ProblemJsonAndKeepsOneRow(string name)
    {
        using var client = _factory.CreateClient();
        await client.PostCategoryAsync("Hogar");

        var response = await client.PostCategoryAsync(name);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(1, await _factory.CountNonSeedCategoriesAsync());
    }

    [Theory]
    [InlineData("electronica")]
    [InlineData("ROPA")]
    [InlineData("Juguetes")]
    public async Task NameOfASeed_Returns409(string name)
    {
        using var client = _factory.CreateClient();

        var response = await client.PostCategoryAsync(name);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task EnyeIsNotTreatedAsN()
    {
        using var client = _factory.CreateClient();
        await client.PostCategoryAsync("Año");

        var response = await client.PostCategoryAsync("Ano");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task SimultaneousPostsWithTheSameName_OneCreatesTheOtherConflicts()
    {
        using var client = _factory.CreateClient();

        var responses = await Task.WhenAll(client.PostCategoryAsync("Hogar"), client.PostCategoryAsync("hogar"));

        var statuses = responses.Select(r => r.StatusCode).Order().ToArray();
        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], statuses);
        Assert.Equal(1, await _factory.CountNonSeedCategoriesAsync());
    }

    private static async Task AssertNameErrorAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty("name", out _), "Expected an error for 'name'.");
    }
}

[Collection(PostgresDefinition.Name)]
[Trait("Category", "Docker")]
public class CreateCategoryFlagTests(PostgresFixture postgres)
{
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task FlagOffOrMissing_Returns404AndStoresNothing(bool? flag)
    {
        await using var factory = new ApiFactory(postgres.ConnectionString, flag);
        await factory.ResetCategoriesAsync();
        using var client = factory.CreateClient();

        var response = await client.PostCategoryAsync("Hogar");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, await factory.CountNonSeedCategoriesAsync());
    }
}
