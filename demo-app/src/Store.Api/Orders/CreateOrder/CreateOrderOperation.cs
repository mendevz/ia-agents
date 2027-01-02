using Microsoft.EntityFrameworkCore;
using Store.Api.External;
using Store.Api.Results;

namespace Store.Api.Orders.CreateOrder;

internal static class CreateOrderOperation
{
    public static async Task<Result<CreateOrderResponse>> ExecuteAsync(ApiDbContext db, List<CreateOrderLineRequest> requestLines, CancellationToken ct)
    {
        var merged = OrderLines.Merge([.. requestLines.Select(l => new OrderLineInput(l.ProductId, l.Quantity))]);

        if (merged.Any(l => l.Quantity > CreateOrderEndpoint.MaxQuantity))
        {
            return Result.Failure<CreateOrderResponse>(
                Error.Validation("lines", "orders.quantity_too_high", $"The total quantity of a product must be at most {CreateOrderEndpoint.MaxQuantity}."));
        }

        var ids = merged.Select(l => l.ProductId).ToList();
        var products = await db.Products
            .Where(p => ids.Contains(p.Id))
            .Select(p => new { p.Id, p.Price, p.IsActive })
            .ToDictionaryAsync(p => p.Id, ct);

        foreach (var line in merged)
        {
            if (!products.TryGetValue(line.ProductId, out var product))
            {
                return Result.Failure<CreateOrderResponse>(
                    Error.Validation($"lines[{line.FirstIndex}].productId", "orders.product_not_found", "The product does not exist."));
            }

            if (!product.IsActive)
            {
                return Result.Failure<CreateOrderResponse>(
                    Error.Validation($"lines[{line.FirstIndex}].productId", "orders.product_inactive", "The product is not active."));
            }
        }

        var orderLines = merged
            .Select(l => new OrderLine { ProductId = l.ProductId, Quantity = l.Quantity, UnitPrice = products[l.ProductId].Price })
            .ToList();
        var order = new Order
        {
            Id = Guid.NewGuid(),
            Status = OrderStatus.Pending,
            Total = orderLines.Sum(l => l.Quantity * l.UnitPrice),
            Lines = orderLines,
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);

        return Result.Success(new CreateOrderResponse(
            order.Id,
            order.Status.ToString(),
            order.Total,
            [.. orderLines.Select(l => new CreateOrderLineResponse(l.ProductId, l.Quantity, l.UnitPrice))]));
    }
}
