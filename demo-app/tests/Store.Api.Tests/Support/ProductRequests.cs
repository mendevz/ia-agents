using System.Net.Http.Json;

namespace Store.Api.Tests.Support;

public static class ProductRequests
{
    public static Task<HttpResponseMessage> PostProductAsync(
        this HttpClient client,
        string name,
        bool? isActive = null,
        decimal price = 10.50m,
        string? description = null)
    {
        var body = new Dictionary<string, object?>
        {
            ["name"] = name,
            ["description"] = description,
            ["price"] = price,
            ["categoryId"] = SeedCategories.Ropa,
        };
        if (isActive is not null)
        {
            body["isActive"] = isActive;
        }

        return client.PostAsJsonAsync("/products", body);
    }
}
