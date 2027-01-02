using Store.Api.External;

namespace Store.Api.Orders.CreateOrder;

internal sealed record CreateOrderLineRequest(Guid ProductId = default, int Quantity = 0);

internal sealed record CreateOrderRequest(List<CreateOrderLineRequest>? Lines = null);

internal sealed record CreateOrderLineResponse(Guid ProductId, int Quantity, decimal UnitPrice);

internal sealed record CreateOrderResponse(Guid Id, string Status, decimal Total, List<CreateOrderLineResponse> Lines);

internal static class CreateOrderEndpoint
{
    public const int MaxQuantity = 100;

    public static RouteGroupBuilder MapCreateOrder(this RouteGroupBuilder group)
    {
        group.MapPost("/", async Task<IResult> (CreateOrderRequest request, ApiDbContext db, CancellationToken ct) =>
        {
            var errors = Validate(request);
            if (errors.Count > 0)
            {
                return TypedResults.ValidationProblem(errors);
            }

            var result = await CreateOrderOperation.ExecuteAsync(db, request.Lines!, ct);
            return result.ToHttpResult(order => TypedResults.Created($"/orders/{order.Id}", order));
        });
        return group;
    }

    private static Dictionary<string, string[]> Validate(CreateOrderRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.Lines is null || request.Lines.Count == 0)
        {
            errors["lines"] = ["Lines is required and must not be empty."];
            return errors;
        }

        for (int i = 0; i < request.Lines.Count; i++)
        {
            var line = request.Lines[i];
            if (line is null || line.ProductId == Guid.Empty)
            {
                errors[$"lines[{i}].productId"] = ["ProductId is required."];
            }

            if (line is null || line.Quantity < 1 || line.Quantity > MaxQuantity)
            {
                errors[$"lines[{i}].quantity"] = [$"Quantity must be between 1 and {MaxQuantity}."];
            }
        }

        return errors;
    }
}
