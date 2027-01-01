using System.Net;
using Store.Api.Tests.Support;

namespace Store.Api.Tests.Products.ListProducts;

public class ListProductsErrorTests
{
    [Fact]
    public async Task UnreachableDatabase_Returns500ProblemJsonWithoutExceptionDetails()
    {
        await using var factory = new ApiFactory("Host=localhost;Port=1;Database=store-database;Username=x;Password=x;Timeout=2;Command Timeout=2");
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/products");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        string body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Npgsql", body);
        Assert.DoesNotContain("Exception", body);
        Assert.DoesNotContain("refused", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(" at ", body);
    }
}
