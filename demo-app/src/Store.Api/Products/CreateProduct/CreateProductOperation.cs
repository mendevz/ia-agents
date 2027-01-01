using Microsoft.EntityFrameworkCore;
using Npgsql;
using Store.Api.External;
using Store.Api.Results;

namespace Store.Api.Products.CreateProduct;

internal static class CreateProductOperation
{
    private static readonly Error NameTaken = Error.Conflict("products.name_taken", "A product with that name already exists.");

    private static readonly Error CategoryNotFound = Error.Validation("categoryId", "products.category_not_found", "The category does not exist.");

    public static async Task<Result<CreateProductResponse>> ExecuteAsync(ApiDbContext db, string trimmedName, CreateProductRequest request, CancellationToken ct)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId, ct))
        {
            return Result.Failure<CreateProductResponse>(CategoryNotFound);
        }

        string normalizedName = ProductName.Normalize(trimmedName);
        if (await db.Products.AnyAsync(p => p.NormalizedName == normalizedName, ct))
        {
            return Result.Failure<CreateProductResponse>(NameTaken);
        }

        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = trimmedName,
            NormalizedName = normalizedName,
            Description = request.Description,
            Price = request.Price,
            CategoryId = request.CategoryId,
            IsActive = request.IsActive ?? true,
        };
        db.Products.Add(product);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // A simultaneous request took the name between the check and the insert.
            return Result.Failure<CreateProductResponse>(NameTaken);
        }

        return Result.Success(
            new CreateProductResponse(product.Id, product.Name, product.Description, product.Price, product.CategoryId, product.IsActive));
    }
}
