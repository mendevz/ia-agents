using Microsoft.AspNetCore.Http.HttpResults;
using Store.Api.Orders;

namespace Store.Api.Tests.Orders;

public class OrderCatalogTests
{
    private sealed class CountingOrderStore(IEnumerable<Order>? orders = null) : IOrderStore
    {
        private readonly InMemoryOrderStore _inner = new(orders);

        public int FindCalls { get; private set; }

        public Order? Find(Guid id)
        {
            FindCalls++;
            return _inner.Find(id);
        }

        public void Add(Order order) => _inner.Add(order);
    }

    [Fact]
    public void GetOrder_TwiceWithSameId_CallsTheStoreOnce()
    {
        var order = new Order(Guid.NewGuid(), "Pending", [new OrderItem("p1", "Pen", 1, 1.50m)]);
        var store = new CountingOrderStore([order]);
        var catalog = new OrderCatalog(store);

        var first = GetOrderEndpoint.GetOrder(order.Id, catalog);
        var second = GetOrderEndpoint.GetOrder(order.Id, catalog);

        Assert.IsType<Ok<OrderDetailsResponse>>(first);
        Assert.IsType<Ok<OrderDetailsResponse>>(second);
        Assert.Equal(1, store.FindCalls);
    }

    [Fact]
    public void PostThenGet_NewOrder_ReturnsItWithoutAnotherStoreCall()
    {
        var store = new CountingOrderStore();
        var catalog = new OrderCatalog(store);

        var created = Assert.IsType<Created<CreateOrderResponse>>(
            CreateOrderEndpoint.CreateOrder(new CreateOrderRequest([new CreateOrderItem("p1", 2m)]), catalog));
        var result = GetOrderEndpoint.GetOrder(created.Value!.Id, catalog);

        var ok = Assert.IsType<Ok<OrderDetailsResponse>>(result);
        Assert.Equal(created.Value.Id, ok.Value!.Id);
        Assert.Equal(0, store.FindCalls);
    }
}
