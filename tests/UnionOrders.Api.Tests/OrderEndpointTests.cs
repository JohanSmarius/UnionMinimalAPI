using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using UnionOrders.Api.Contracts;
using UnionOrders.Api.Domain;
using UnionOrders.Api.Infrastructure;

namespace UnionOrders.Api.Tests;

public class OrderEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public OrderEndpointTests(WebApplicationFactory<Program> factory) => _factory = factory;

    private static CreateOrderRequest Request(string productId = "keyboard", int quantity = 1, string token = "approve", string customerId = "customer-1") =>
        new() { CustomerId = customerId, ProductId = productId, Quantity = quantity, PaymentToken = token };

    [Fact]
    public async Task Successful_order_can_be_retrieved()
    {
        using var client = _factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/orders", Request());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<OrderPlaced>();
        Assert.NotNull(order);
        Assert.Equal($"/orders/{order.Id}", response.Headers.Location?.OriginalString);

        var stored = await client.GetFromJsonAsync<OrderPlaced>($"/orders/{order.Id}");
        Assert.Equal(order, stored);
    }

    [Theory]
    [InlineData("missing", 1, "approve", "en-US", HttpStatusCode.NotFound, "product_not_found", "Product 'missing' was not found.")]
    [InlineData("missing", 1, "approve", "nl-NL", HttpStatusCode.NotFound, "product_not_found", "Product 'missing' is niet gevonden.")]
    [InlineData("keyboard", 4, "approve", "en-US", HttpStatusCode.Conflict, "out_of_stock", "Product 'keyboard' has only 3 unit(s) in stock.")]
    [InlineData("keyboard", 4, "approve", "nl-NL", HttpStatusCode.Conflict, "out_of_stock", "Er zijn slechts 3 exemplaren van product 'keyboard' op voorraad.")]
    [InlineData("mouse", 1, "decline", "en-US", HttpStatusCode.BadRequest, "payment_declined", "The payment was declined.")]
    [InlineData("mouse", 1, "decline", "nl-NL", HttpStatusCode.BadRequest, "payment_declined", "De betaling is geweigerd.")]
    public async Task Domain_failures_are_mapped_and_localized(
        string product, int quantity, string token, string culture, HttpStatusCode status, string code, string message)
    {
        using var client = _factory.CreateClient();
        using var response = await client.PostAsJsonAsync($"/orders?culture={culture}", Request(product, quantity, token));

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(new ErrorResponse(code, message), await response.Content.ReadFromJsonAsync<ErrorResponse>());
    }

    [Fact]
    public async Task Validation_short_circuits_before_product_lookup()
    {
        using var factory = WithFailingCatalog();
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/orders", Request(customerId: "unknown"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Unexpected_errors_are_not_mapped_as_business_errors()
    {
        using var factory = WithFailingCatalog();
        using var client = factory.CreateClient();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            client.PostAsJsonAsync("/orders", Request()));
        Assert.Equal("Catalog failed", error.Message);
    }

    private WebApplicationFactory<Program> WithFailingCatalog() =>
        _factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureServices(services =>
                services.Replace(ServiceDescriptor.Singleton<IProductCatalog, FailingCatalog>()));
        });

    private sealed class FailingCatalog : IProductCatalog
    {
        public Task<Product?> FindAsync(string productId, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Catalog failed");
    }
}
