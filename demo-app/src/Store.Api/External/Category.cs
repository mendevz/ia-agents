namespace Store.Api.External;

internal sealed class Category
{
    public Guid Id { get; init; }

    public required string Name { get; init; }

    public required string NormalizedName { get; init; }
}
