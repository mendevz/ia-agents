using Store.Api.Orders;

namespace Store.Api.Tests.Orders;

public class OrderCatalogTests
{
    private sealed class CountingOrderStore(params Order[] orders) : IOrderStore
    {
        private readonly Dictionary<Guid, Order> _orders = orders.ToDictionary(o => o.Id);

        public int FindCalls { get; private set; }

        public void Add(Order order) => _orders[order.Id] = order;

        public Order? Find(Guid id)
        {
            FindCalls++;
            return _orders.GetValueOrDefault(id);
        }
    }

    private static Order SampleOrder() =>
        new(Guid.NewGuid(), "Pending", [new OrderItem("p1", "Pen", 2, 1.50m)]);

    [Fact]
    public void Find_TwiceWithSameId_CallsStoreOnce()
    {
        var order = SampleOrder();
        var store = new CountingOrderStore(order);
        var catalog = new OrderCatalog(store);

        var first = catalog.Find(order.Id);
        var second = catalog.Find(order.Id);

        Assert.Equal(order, first);
        Assert.Equal(order, second);
        Assert.Equal(1, store.FindCalls);
    }

    [Fact]
    public void Add_ThenFind_ReturnsNewOrderWithoutCallingStore()
    {
        var store = new CountingOrderStore();
        var catalog = new OrderCatalog(store);
        var order = SampleOrder();

        catalog.Add(order);
        var found = catalog.Find(order.Id);

        Assert.Equal(order, found);
        Assert.Equal(0, store.FindCalls);
    }
}
