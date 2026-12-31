namespace Store.Api.Orders;

public record CreateOrderItem(string ProductId, decimal UnitPrice);

public record CreateOrderRequest(IReadOnlyList<CreateOrderItem> Items);

public record CreateOrderResponse(Guid Id);

public static class CreateOrderEndpoint
{
    public const string NoItemsMessage = "An order needs at least one item.";
    private const string PendingStatus = "Pending";

    public static IEndpointRouteBuilder MapCreateOrder(this IEndpointRouteBuilder app)
    {
        app.MapPost("/orders", CreateOrder)
            .WithName("CreateOrder");
        return app;
    }

    public static IResult CreateOrder(CreateOrderRequest request, IOrderStore store)
    {
        if (request.Items is null || request.Items.Count == 0)
        {
            return TypedResults.BadRequest(new OrderError(NoItemsMessage));
        }

        // Price is a snapshot taken at order time; quantity and name are not part of this request.
        var items = request.Items
            .Select(i => new OrderItem(i.ProductId, i.ProductId, 1, i.UnitPrice))
            .ToList();
        var order = new Order(Guid.NewGuid(), PendingStatus, items);
        store.Add(order);

        return TypedResults.Created($"/orders/{order.Id}", new CreateOrderResponse(order.Id));
    }
}
