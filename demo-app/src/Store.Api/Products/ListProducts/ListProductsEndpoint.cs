using Microsoft.EntityFrameworkCore;
using Store.Api.External;

namespace Store.Api.Products.ListProducts;

internal sealed record ListProductsItem(Guid Id, string Name, string? Description, decimal Price, Guid CategoryId, bool IsActive);

internal sealed record ListProductsResponse(IReadOnlyList<ListProductsItem> Items, int Page, int PageSize, int TotalCount);

internal static class ListProductsEndpoint
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

    public static RouteGroupBuilder MapListProducts(this RouteGroupBuilder group)
    {
        group.MapGet("/", async Task<IResult> (ApiDbContext db, CancellationToken ct, int page = 1, int pageSize = DefaultPageSize) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (page < 1)
            {
                errors["page"] = ["Page must be at least 1."];
            }

            if (pageSize is < 1 or > MaxPageSize)
            {
                errors["pageSize"] = [$"PageSize must be between 1 and {MaxPageSize}."];
            }

            if (errors.Count > 0)
            {
                return TypedResults.ValidationProblem(errors);
            }

            int totalCount = await db.Products.CountAsync(ct);
            var items = await db.Products
                .OrderBy(p => p.Name)
                .ThenBy(p => p.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new ListProductsItem(p.Id, p.Name, p.Description, p.Price, p.CategoryId, p.IsActive))
                .ToListAsync(ct);

            return TypedResults.Ok(new ListProductsResponse(items, page, pageSize, totalCount));
        });
        return group;
    }
}
