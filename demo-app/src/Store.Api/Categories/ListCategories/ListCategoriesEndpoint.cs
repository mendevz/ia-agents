using Microsoft.EntityFrameworkCore;
using Store.Api.External;

namespace Store.Api.Categories.ListCategories;

internal sealed record ListCategoriesItem(Guid Id, string Name);

internal sealed record ListCategoriesResponse(IReadOnlyList<ListCategoriesItem> Items);

internal static class ListCategoriesEndpoint
{
    public static RouteGroupBuilder MapListCategories(this RouteGroupBuilder group)
    {
        group.MapGet("/", async Task<IResult> (ApiDbContext db, CancellationToken ct) =>
        {
            var items = await db.Categories
                .OrderBy(c => c.Name)
                .Select(c => new ListCategoriesItem(c.Id, c.Name))
                .ToListAsync(ct);
            return TypedResults.Ok(new ListCategoriesResponse(items));
        });
        return group;
    }
}
