namespace Store.Api.Orders.CreateOrder;

internal sealed record OrderLineInput(Guid ProductId, int Quantity);

internal sealed record MergedOrderLine(Guid ProductId, int Quantity, int FirstIndex);

internal static class OrderLines
{
    /// <summary>One line per product, with quantities summed and the index of the first request line of each product.</summary>
    public static List<MergedOrderLine> Merge(IReadOnlyList<OrderLineInput> lines)
    {
        var merged = new List<MergedOrderLine>();
        var positions = new Dictionary<Guid, int>();
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (positions.TryGetValue(line.ProductId, out int position))
            {
                merged[position] = merged[position] with { Quantity = merged[position].Quantity + line.Quantity };
            }
            else
            {
                positions[line.ProductId] = merged.Count;
                merged.Add(new MergedOrderLine(line.ProductId, line.Quantity, i));
            }
        }

        return merged;
    }
}
