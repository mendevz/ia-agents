using Store.Api.Orders.CreateOrder;

namespace Store.Api.Tests.Orders.CreateOrder;

public class OrderLinesTests
{
    private static readonly Guid A = Guid.Parse("00000000-0000-0000-0000-00000000000a");
    private static readonly Guid B = Guid.Parse("00000000-0000-0000-0000-00000000000b");

    [Fact]
    public void Merge_SumsQuantitiesOfTheSameProduct()
    {
        var merged = OrderLines.Merge([new(A, 2), new(A, 3)]);

        var line = Assert.Single(merged);
        Assert.Equal(A, line.ProductId);
        Assert.Equal(5, line.Quantity);
    }

    [Fact]
    public void Merge_LeavesDistinctProductsIntact()
    {
        var merged = OrderLines.Merge([new(A, 2), new(B, 3)]);

        Assert.Equal(2, merged.Count);
        Assert.Equal(2, merged.Single(l => l.ProductId == A).Quantity);
        Assert.Equal(3, merged.Single(l => l.ProductId == B).Quantity);
    }

    [Fact]
    public void Merge_KeepsTheIndexOfTheFirstLineOfEachProduct()
    {
        var merged = OrderLines.Merge([new(A, 1), new(B, 1), new(A, 1), new(B, 1)]);

        Assert.Equal(0, merged.Single(l => l.ProductId == A).FirstIndex);
        Assert.Equal(1, merged.Single(l => l.ProductId == B).FirstIndex);
    }
}
