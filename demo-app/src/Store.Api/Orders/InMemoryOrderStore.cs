using System.Collections.Concurrent;

namespace Store.Api.Orders;

public interface IOrderStore
{
    Order? Find(Guid id);

    void Add(Order order);
}

public sealed class InMemoryOrderStore : IOrderStore
{
    private readonly ConcurrentDictionary<Guid, Order> _orders = new();

    public InMemoryOrderStore(IEnumerable<Order>? orders = null)
    {
        foreach (var order in orders ?? [])
        {
            _orders[order.Id] = order;
        }
    }

    public Order? Find(Guid id) => _orders.TryGetValue(id, out var order) ? order : null;

    public void Add(Order order) => _orders[order.Id] = order;
}
