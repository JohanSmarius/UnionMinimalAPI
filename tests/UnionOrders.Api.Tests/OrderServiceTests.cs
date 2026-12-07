using UnionOrders.Api.Contracts;
using UnionOrders.Api.Domain;
using UnionOrders.Api.Infrastructure;

namespace UnionOrders.Api.Tests;

public class OrderServiceTests
{
    private readonly OrderStore _orders = new();

    private OrderService CreateService() =>
        new(new DemoProductCatalog(), new DemoPaymentGateway(), _orders);

    private static CreateOrderRequest Request(string productId, int quantity = 1, string token = "approve", string? coupon = null) =>
        new() { CustomerId = "customer-1", ProductId = productId, Quantity = quantity, PaymentToken = token, CouponCode = coupon };

    [Fact]
    public async Task Successful_order_is_priced_and_stored()
    {
        var result = await CreateService().PlaceAsync(Request("keyboard", 2, coupon: "SAVE10"), default);

        Assert.Equal(143.91m, result.Total);
        Assert.Equal("keyboard", result.ProductId);
        Assert.Equal(2, result.Quantity);
        Assert.Equal(result, _orders.Find(result.Id));
    }

    [Fact]
    public async Task Missing_product_throws_with_product_id()
    {
        var error = await Assert.ThrowsAsync<ProductNotFoundException>(() =>
            CreateService().PlaceAsync(Request("missing"), default));

        Assert.Equal("missing", error.ProductId);
    }

    [Fact]
    public async Task Insufficient_stock_throws_with_stock_data()
    {
        var error = await Assert.ThrowsAsync<OutOfStockException>(() =>
            CreateService().PlaceAsync(Request("keyboard", 4), default));

        Assert.Equal("keyboard", error.ProductId);
        Assert.Equal(3, error.AvailableStock);
    }

    [Fact]
    public async Task Declined_payment_throws()
    {
        await Assert.ThrowsAsync<PaymentDeclinedException>(() =>
            CreateService().PlaceAsync(Request("mouse", token: "decline"), default));
    }

    [Fact]
    public async Task Cancellation_is_not_a_business_failure()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            CreateService().PlaceAsync(Request("mouse"), cancellation.Token));
    }
}
