namespace Store.Api.Orders;

public record CreateOrderRequest(IReadOnlyList<OrderItem> Items);

public static class CreateOrderEndpoint
{
    public static IEndpointRouteBuilder MapCreateOrder(this IEndpointRouteBuilder app)
    {
        app.MapPost("/orders", CreateOrder)
            .WithName("CreateOrder");
        return app;
    }

    public static IResult CreateOrder(CreateOrderRequest request, IOrderStore store)
    {
        var order = new Order(Guid.NewGuid(), "Pending", request.Items);
        store.Add(order);

        decimal total = order.Items.Sum(i => i.Quantity * i.UnitPrice);
        return TypedResults.Created($"/orders/{order.Id}",
            new OrderDetailsResponse(order.Id, order.Status, order.Items, total));
    }
}
