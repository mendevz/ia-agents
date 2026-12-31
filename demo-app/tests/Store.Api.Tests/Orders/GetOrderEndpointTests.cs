using Microsoft.AspNetCore.Http.HttpResults;
using Store.Api.Orders;

namespace Store.Api.Tests.Orders;

public class GetOrderEndpointTests
{
    [Fact]
    public void GetOrder_WithTwoItems_ReturnsOkWithItemsAndTotal()
    {
        var order = new Order(Guid.NewGuid(), "Pending",
        [
            new OrderItem("p1", "Pen", 2, 1.50m),
            new OrderItem("p2", "Notebook", 1, 4.00m),
        ]);
        var store = new InMemoryOrderStore([order]);

        var result = GetOrderEndpoint.GetOrder(order.Id, store);

        var ok = Assert.IsType<Ok<OrderDetailsResponse>>(result);
        Assert.Equal("Pending", ok.Value!.Status);
        Assert.Equal(2, ok.Value.Items.Count);
        Assert.Equal(7.00m, ok.Value.Total);
    }

    [Fact]
    public void GetOrder_WithoutItems_ReturnsBadRequestWithFriendlyMessage()
    {
        var order = new Order(Guid.NewGuid(), "Pending", []);
        var store = new InMemoryOrderStore([order]);

        var result = GetOrderEndpoint.GetOrder(order.Id, store);

        var bad = Assert.IsType<BadRequest<OrderError>>(result);
        Assert.Equal("This order has no items.", bad.Value!.Message);
    }

    [Fact]
    public void GetOrder_UnknownId_ReturnsNotFound()
    {
        var result = GetOrderEndpoint.GetOrder(Guid.NewGuid(), new InMemoryOrderStore());

        Assert.IsType<NotFound>(result);
    }

    [Fact]
    public void GetOrder_SampleFakeOrderId_ReturnsOkWithSeededOrder()
    {
        var store = new OrderCatalog(new InMemoryOrderStore(FakeOrders.Data));

        var result = GetOrderEndpoint.GetOrder(FakeOrders.SampleOrderId, store);

        var ok = Assert.IsType<Ok<OrderDetailsResponse>>(result);
        Assert.Equal("Pending", ok.Value!.Status);
        Assert.Equal(7.00m, ok.Value.Total);
    }
}
