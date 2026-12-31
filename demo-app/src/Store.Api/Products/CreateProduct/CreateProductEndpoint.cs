using Store.Api.External;

namespace Store.Api.Products.CreateProduct;

internal sealed record CreateProductRequest(string Name = "", string? Description = null, decimal Price = 0, Guid CategoryId = default, bool? IsActive = null);

internal sealed record CreateProductResponse(Guid Id, string Name, string? Description, decimal Price, Guid CategoryId, bool IsActive);

internal static class CreateProductEndpoint
{
    public const int MaxNameLength = 200;
    public const int MaxDescriptionLength = 2000;

    public static RouteGroupBuilder MapCreateProduct(this RouteGroupBuilder group)
    {
        group.MapPost("/", async Task<IResult> (CreateProductRequest request, ApiDbContext db, CancellationToken ct) =>
        {
            string name = request.Name?.Trim() ?? "";
            var errors = Validate(request, name);
            if (errors.Count > 0)
            {
                return TypedResults.ValidationProblem(errors);
            }

            var result = await CreateProductOperation.ExecuteAsync(db, name, request, ct);
            return result.ToHttpResult(product => TypedResults.Created($"/products/{product.Id}", product));
        });
        return group;
    }

    private static Dictionary<string, string[]> Validate(CreateProductRequest request, string name)
    {
        var errors = new Dictionary<string, string[]>();
        if (name.Length == 0)
        {
            errors["name"] = ["Name is required."];
        }
        else if (name.Length > MaxNameLength)
        {
            errors["name"] = [$"Name must be at most {MaxNameLength} characters."];
        }

        if (request.Description?.Length > MaxDescriptionLength)
        {
            errors["description"] = [$"Description must be at most {MaxDescriptionLength} characters."];
        }

        if (request.Price <= 0)
        {
            errors["price"] = ["Price must be greater than 0."];
        }
        else if (decimal.Round(request.Price, 2) != request.Price)
        {
            errors["price"] = ["Price must have at most 2 decimals."];
        }

        if (request.CategoryId == Guid.Empty)
        {
            errors["categoryId"] = ["CategoryId is required."];
        }

        return errors;
    }
}
