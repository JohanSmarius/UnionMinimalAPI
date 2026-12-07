namespace UnionOrders.Api.Domain;

public sealed class ProductNotFoundException(string productId)
    : Exception($"Product '{productId}' was not found.")
{
    public string ProductId { get; } = productId;
}

public sealed class OutOfStockException(string productId, int availableStock)
    : Exception($"Product '{productId}' has only {availableStock} unit(s) in stock.")
{
    public string ProductId { get; } = productId;
    public int AvailableStock { get; } = availableStock;
}

public sealed class PaymentDeclinedException()
    : Exception("The payment was declined.");
