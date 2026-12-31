using Microsoft.EntityFrameworkCore;
using Store.Api.External;

namespace Store.Api.Products.GetProduct;

internal sealed record GetProductResponse(Guid Id, string Name, string? Description, decimal Price, Guid CategoryId, bool IsActive);

internal static class GetProductEndpoint
{
    public static RouteGroupBuilder MapGetProduct(this RouteGroupBuilder group)
    {
        group.MapGet("/{id:guid}", async Task<IResult> (Guid id, ApiDbContext db, CancellationToken ct) =>
        {
            var product = await db.Products
                .Where(p => p.Id == id)
                .Select(p => new GetProductResponse(p.Id, p.Name, p.Description, p.Price, p.CategoryId, p.IsActive))
                .FirstOrDefaultAsync(ct);

            return product is null ? TypedResults.NotFound() : TypedResults.Ok(product);
        });
        return group;
    }
}
