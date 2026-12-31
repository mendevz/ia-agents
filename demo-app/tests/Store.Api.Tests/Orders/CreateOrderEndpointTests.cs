using Microsoft.AspNetCore.Http.HttpResults;
using Store.Api.Orders;

namespace Store.Api.Tests.Orders;

public class CreateOrderEndpointTests
{
    [Fact]
    public void CreateOrder_WithItems_ReturnsCreatedWithNewIdAndStoresOrder()
    {
        var store = new InMemoryOrderStore();
        var request = new CreateOrderRequest(
        [
            new CreateOrderItem("p1", 1.50m),
            new CreateOrderItem("p2", 4.00m),
        ]);

        var result = CreateOrderEndpoint.CreateOrder(request, store);

        var created = Assert.IsType<Created<CreateOrderResponse>>(result);
        var id = created.Value!.Id;
        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal($"/orders/{id}", created.Location);
        var stored = store.Find(id);
        Assert.NotNull(stored);
        Assert.Equal(2, stored.Items.Count);
        Assert.Equal(4.00m, stored.Items[1].UnitPrice);
    }

    [Fact]
    public void CreateOrder_WithSingleItem_ReturnsCreated()
    {
        var request = new CreateOrderRequest([new CreateOrderItem("p1", 2m)]);

        var result = CreateOrderEndpoint.CreateOrder(request, new InMemoryOrderStore());

        Assert.IsType<Created<CreateOrderResponse>>(result);
    }

    [Fact]
    public void CreateOrder_WithoutItems_ReturnsBadRequestWithFriendlyMessage()
    {
        var store = new InMemoryOrderStore();

        var result = CreateOrderEndpoint.CreateOrder(new CreateOrderRequest([]), store);

        var bad = Assert.IsType<BadRequest<OrderError>>(result);
        Assert.Equal("An order needs at least one item.", bad.Value!.Message);
    }

    [Fact]
    public void CreateOrder_NullItems_ReturnsBadRequest()
    {
        var result = CreateOrderEndpoint.CreateOrder(new CreateOrderRequest(null!), new InMemoryOrderStore());

        Assert.IsType<BadRequest<OrderError>>(result);
    }
}
