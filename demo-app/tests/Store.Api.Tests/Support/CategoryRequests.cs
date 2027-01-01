using System.Net.Http.Json;

namespace Store.Api.Tests.Support;

public static class SeedCategories
{
    public static readonly Guid Ropa = new("6b1f0c52-3a0e-4f5e-9d1a-0a1b2c3d4e01");
    public static readonly Guid Juguetes = new("6b1f0c52-3a0e-4f5e-9d1a-0a1b2c3d4e02");
    public static readonly Guid Electronica = new("6b1f0c52-3a0e-4f5e-9d1a-0a1b2c3d4e03");
}

public static class CategoryRequests
{
    public static Task<HttpResponseMessage> PostCategoryAsync(this HttpClient client, string name) =>
        client.PostAsJsonAsync("/categories", new { name });
}
