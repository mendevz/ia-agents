using Microsoft.EntityFrameworkCore;
using Npgsql;
using Store.Api.External;
using Store.Api.Results;

namespace Store.Api.Categories.CreateCategory;

internal static class CreateCategoryOperation
{
    private static readonly Error NameTaken = Error.Conflict("categories.name_taken", "A category with that name already exists.");

    public static async Task<Result<CreateCategoryResponse>> ExecuteAsync(ApiDbContext db, string trimmedName, CancellationToken ct)
    {
        string normalizedName = CategoryName.Normalize(trimmedName);
        if (await db.Categories.AnyAsync(c => c.NormalizedName == normalizedName, ct))
        {
            return Result.Failure<CreateCategoryResponse>(NameTaken);
        }

        var category = new Category { Id = Guid.NewGuid(), Name = trimmedName, NormalizedName = normalizedName };
        db.Categories.Add(category);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // A simultaneous request took the name between the check and the insert.
            return Result.Failure<CreateCategoryResponse>(NameTaken);
        }

        return Result.Success(new CreateCategoryResponse(category.Id, category.Name));
    }
}
