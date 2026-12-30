namespace Store.Api.Orders;

public record OrderItem(string ProductId, string Name, int Quantity, decimal UnitPrice);

public record Order(Guid Id, string Status, IReadOnlyList<OrderItem> Items);

public record OrderDetailsResponse(Guid Id, string Status, IReadOnlyList<OrderItem> Items, decimal Total);

public record OrderError(string Message);
