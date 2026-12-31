using System.Collections.Concurrent;

namespace Store.Api.Orders;

/// <summary>
/// Coordinates reads and writes against the order store and keeps an in-memory cache of orders.
/// There is no update or delete yet, so entries never expire.
/// </summary>
public sealed class OrderCatalog(IOrderStore store) : IOrderStore
{
    private readonly ConcurrentDictionary<Guid, Order> _cache = new();

    public Order? Find(Guid id)
    {
        if (_cache.TryGetValue(id, out var cached))
        {
            return cached;
        }

        var order = store.Find(id);
        if (order is not null)
        {
            _cache[id] = order;
        }

        return order;
    }

    public void Add(Order order)
    {
        store.Add(order);
        _cache[order.Id] = order;
    }
}
