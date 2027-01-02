using Microsoft.EntityFrameworkCore;
using Store.Api.External;

namespace Store.Api.Orders.GetOrder;

internal sealed record GetOrderLineResponse(Guid ProductId, int Quantity, decimal UnitPrice);

internal sealed record GetOrderResponse(Guid Id, string Status, decimal Total, List<GetOrderLineResponse> Lines);

internal static class GetOrderEndpoint
{
    public static RouteGroupBuilder MapGetOrder(this RouteGroupBuilder group)
    {
        group.MapGet("/{id:guid}", async Task<IResult> (Guid id, ApiDbContext db, CancellationToken ct) =>
        {
            var order = await db.Orders
                .AsNoTracking()
                .Where(o => o.Id == id)
                .Select(o => new
                {
                    o.Id,
                    o.Status,
                    o.Total,
                    Lines = o.Lines.Select(l => new GetOrderLineResponse(l.ProductId, l.Quantity, l.UnitPrice)).ToList(),
                })
                .FirstOrDefaultAsync(ct);

            return order is null
                ? TypedResults.NotFound()
                : TypedResults.Ok(new GetOrderResponse(order.Id, order.Status.ToString(), order.Total, order.Lines));
        });
        return group;
    }
}
