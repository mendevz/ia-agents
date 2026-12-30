namespace Store.Api.Orders;

public static class GetOrderEndpoint
{
    public static IEndpointRouteBuilder MapGetOrder(this IEndpointRouteBuilder app)
    {
        app.MapGet("/orders/{orderId:guid}", GetOrder)
            .WithName("GetOrder");
        return app;
    }

    public static IResult GetOrder(Guid orderId, IOrderStore store)
    {
        var order = store.Find(orderId);
        if (order is null)
        {
            return TypedResults.NotFound();
        }

        if (order.Items.Count == 0)
        {
            return TypedResults.BadRequest(new OrderError("This order has no items."));
        }

        decimal total = order.Items.Sum(i => i.Quantity * i.UnitPrice);
        return TypedResults.Ok(new OrderDetailsResponse(order.Id, order.Status, order.Items, total));
    }
}
