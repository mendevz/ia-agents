using System.Net.Http.Json;

namespace Store.Api.Tests.Support;

public static class OrderRequests
{
    public static Task<HttpResponseMessage> PostOrderAsync(this HttpClient client, params (Guid ProductId, int Quantity)[] lines) =>
        client.PostAsJsonAsync("/orders", new { lines = lines.Select(l => new { productId = l.ProductId, quantity = l.Quantity }) });

    public static Task<HttpResponseMessage> GetOrderAsync(this HttpClient client, Guid id) => client.GetAsync($"/orders/{id}");
}
