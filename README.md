# UnionOrders — .NET 11 Minimal API demo

A conference-friendly example of **custom domain exceptions**, **native asynchronous Minimal API validation**, and **localized API error messages**.

## Requirements

- .NET 11 SDK (RC 2 or newer). The example pins `Microsoft.Extensions.Validation` to `11.0.0-rc.2.26504.105` for reproducibility with the October 2026 prerelease SDK.
- Any editor capable of running .NET projects. `Orders.http` works with the Visual Studio HTTP editor or REST Client extensions.

## Run

```sh
dotnet restore
dotnet run --urls http://localhost:5055
```

Run the focused tests with `dotnet test UnionOrders.Api.slnx`.

Open `Orders.http` and send requests individually, or use `curl`:

```sh
curl -i -X POST 'http://localhost:5055/orders?culture=nl-NL' \
  -H 'Content-Type: application/json' \
  -d '{"customerId":"unknown-customer","productId":"keyboard","quantity":2,"paymentToken":"approve"}'
```

## Design

1. ASP.NET Core validates `CreateOrderRequest` *before* the endpoint runs. `[Required]` and `[Range]` are synchronous rules. `IAsyncValidatableObject` checks a customer directory and coupon catalog asynchronously. These independent checks run concurrently via `Task.WhenAll`.
2. On invalid input, the framework returns HTTP 400 with validation details. The handler and domain service never run.
3. On valid input, `OrderService.PlaceAsync` returns `OrderPlaced` on success or throws `ProductNotFoundException`, `OutOfStockException`, or `PaymentDeclinedException`.
4. The Minimal API returns HTTP 201 for success and catches those exceptions to return HTTP 404, 409, and 400 respectively. Unexpected exceptions and cancellation are not converted into business errors.
5. The HTTP layer localizes user-facing messages; the domain models and exceptions contain no HTTP or localization dependencies.

## Localization options

| How | Example | Priority |
| --- | --- | --- |
| Query string | `POST /orders?culture=nl-NL` | First |
| Cookie | `.AspNetCore.Culture=c=nl-NL\|uic=nl-NL` | Second |
| Accept-Language header | `Accept-Language: nl-NL` | Third |
| Default | `en-US` | Fallback |

Translation files are in `Resources/SharedResource.en-US.resx` and `Resources/SharedResource.nl-NL.resx`. The marker `SharedResource.cs` intentionally belongs to the root project namespace; moving it under `Resources` without changing its namespace or conventions can break lookup.

The validator uses two mechanisms:
- Attribute messages (`[Required]`, `[Range]`) use keys resolved by `AddValidation` and its `LocalizerProvider`.
- Messages returned by `IAsyncValidatableObject` use `IStringLocalizer<SharedResource>` explicitly.

## Live-demo exercise: add a new exception

1. Define a `ShippingBlockedException` with a reason in `Domain/OrderExceptions.cs`.
2. Throw it from `OrderService` when an appropriate shipping rule fails.
3. Add a catch in `Program.cs` that maps it to an HTTP response (for example HTTP 422) and localizes the message.
4. Add tests for the exception and its HTTP mapping. Unlike a union switch, exception handling is not checked for exhaustiveness by the compiler.

## Limitations

This is demonstration code, **not a production order-processing system**:
- The directory, coupons, product catalog, and payment gateway are simulated with `Task.Delay`; they do not call real APIs.
- Inventory is not reserved or decremented. A production service needs a transaction/reservation strategy and concurrency control.
- `"approve"` and `"decline"` are fake payment tokens. No payment information should be sent to this sample.
- Orders are stored in memory and disappear when the process restarts.
- Add authentication/authorization, idempotency, persistence, and logging before adapting it for real transactions.

## Official references

- [C# exceptions](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/exceptions/)
- [.NET 11: asynchronous validation for Minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/release-notes/aspnetcore-11)
- [ASP.NET Core validation and localization](https://learn.microsoft.com/en-us/aspnet/core/validation/overview)
- [Localization and resource lookup](https://learn.microsoft.com/en-us/dotnet/core/extensions/localization)
