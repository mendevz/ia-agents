namespace Store.Api.External;

internal sealed class Product
{
    public Guid Id { get; init; }

    public required string Name { get; init; }

    public required string NormalizedName { get; init; }

    public string? Description { get; init; }

    public decimal Price { get; init; }

    public Guid CategoryId { get; init; }

    public bool IsActive { get; init; }
}
