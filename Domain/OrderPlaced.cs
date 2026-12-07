namespace UnionOrders.Api.Domain;

public sealed record OrderPlaced(Guid Id, string ProductId, int Quantity, decimal Total);
