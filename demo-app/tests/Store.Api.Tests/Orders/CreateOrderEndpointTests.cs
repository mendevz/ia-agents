using Microsoft.AspNetCore.Http.HttpResults;
using Store.Api.Orders;

namespace Store.Api.Tests.Orders;

public class CreateOrderEndpointTests
{
    [Fact]
    public void CreateOrder_ThenGetOrder_ReturnsNewOrder()
    {
        var catalog = new OrderCatalog(new InMemoryOrderStore());
        var request = new CreateOrderRequest([new OrderItem("p1", "Pen", 2, 1.50m)]);

        var created = Assert.IsType<Created<OrderDetailsResponse>>(CreateOrderEndpoint.CreateOrder(request, catalog));
        var newId = created.Value!.Id;
        var get = Assert.IsType<Ok<OrderDetailsResponse>>(GetOrderEndpoint.GetOrder(newId, catalog));

        Assert.Equal($"/orders/{newId}", created.Location);
        Assert.Equal("Pending", get.Value!.Status);
        Assert.Equal(3.00m, get.Value.Total);
    }
}
