namespace Store.Api.Orders;

public static class SeedOrders
{
    public static readonly Guid SampleOrderId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static IReadOnlyList<Order> All { get; } =
    [
        new Order(SampleOrderId, "Pending",
        [
            new OrderItem("p1", "Pen", 2, 1.50m),
            new OrderItem("p2", "Notebook", 1, 4.00m),
        ]),
    ];
}
