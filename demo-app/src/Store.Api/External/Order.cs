namespace Store.Api.External;

internal enum OrderStatus
{
    Pending,
}

internal sealed class Order
{
    public Guid Id { get; init; }

    public OrderStatus Status { get; init; }

    public decimal Total { get; init; }

    public List<OrderLine> Lines { get; init; } = [];
}
