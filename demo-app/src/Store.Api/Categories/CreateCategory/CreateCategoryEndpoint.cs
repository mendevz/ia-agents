using Store.Api.External;

namespace Store.Api.Categories.CreateCategory;

internal sealed record CreateCategoryRequest(string? Name = null);

internal sealed record CreateCategoryResponse(Guid Id, string Name);

internal static class CreateCategoryEndpoint
{
    public const int MaxNameLength = 50;

    public static RouteGroupBuilder MapCreateCategory(this RouteGroupBuilder group)
    {
        group.MapPost("/", async Task<IResult> (CreateCategoryRequest request, ApiDbContext db, CancellationToken ct) =>
        {
            string name = request.Name?.Trim() ?? "";
            var errors = Validate(name);
            if (errors.Count > 0)
            {
                return TypedResults.ValidationProblem(errors);
            }

            var result = await CreateCategoryOperation.ExecuteAsync(db, name, ct);
            return result.ToHttpResult(category => TypedResults.Created((string?)null, category));
        });
        return group;
    }

    private static Dictionary<string, string[]> Validate(string name)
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
        else if (!CategoryName.IsLettersOnly(name))
        {
            errors["name"] = ["Name must contain only letters."];
        }

        return errors;
    }
}
