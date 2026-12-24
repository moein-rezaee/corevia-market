[فارسی](./README.fa.md)

# EventBus Extension


```bash
dotnet sln add shared/EventBus/EventBus.csproj
dotnet sln add shared/EventBus.Events/EventBus.Events.csproj
```


```bash
dotnet add <YourService>.Application reference shared/EventBus/EventBus.csproj
dotnet add <YourService>.Application reference shared/EventBus.Events/EventBus.Events.csproj
```


```json
{
  "EventBus": {
    "Enabled": true,
    "DefaultExchange": "onlineshop.events",
    "ExchangeType": "topic",
    "PersistentMessages": true,
    "RoutingKeyPrefix": "event",
    "MaxRetryCount": 3,
    "RetryDelayMs": 1000,
    "AuthEnabled": false,
    "RequireAuthToken": true
  }
}
```

Event auth is provider-agnostic:
- Publisher side: implement `IEventAuthTokenProvider`
- Consumer side: implement `IEventAuthTokenValidator`
- If not provided, default no-op implementations are used.


```csharp
using EventBus;
using MessagingExtension;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMessagingExtension(builder.Configuration);

builder.Services.AddEventBusExtension(builder.Configuration);
```


```csharp
using EventBus.Abstractions;
using EventBus.Events.Order;

public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, OrderDto>
{
    private readonly IEventBus _eventBus;

    public CreateOrderCommandHandler(IEventBus eventBus)
    {
        _eventBus = eventBus;
    }

    public async Task<OrderDto> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        // ... create order logic ...

        // Publish event
        await _eventBus.PublishAsync(new OrderCreated
        {
            OrderId = order.Id,
            OrderNumber = order.Number,
            CustomerId = order.CustomerId,
            TotalAmount = order.TotalAmount,
            ItemCount = order.Items.Count,
            OrderDate = DateTimeOffset.UtcNow,
            CurrencyId = order.CurrencyId,
            TriggeredBy = request.UserId,
            CorrelationId = Activity.Current?.Id
        }, cancellationToken);

        return Map(order);
    }
}
```


```json
{
  "EventBus": {
    "Enabled": true,
    "ConsumerEnabled": true,
    "ConsumerQueue": "orderservice.eventbus",
    "ConsumerPrefetchCount": 10
  }
}
```


```csharp
using EventBus.Abstractions;
using EventBus.Events.Order;

public sealed class OrderCreatedHandler : IEventHandler<OrderCreated>
{
    private readonly ILogger<OrderCreatedHandler> _logger;

    public OrderCreatedHandler(ILogger<OrderCreatedHandler> logger)
    {
        _logger = logger;
    }

    public Task HandleAsync(OrderCreated @event, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Order created: {OrderId}", @event.OrderId);
        // ... handle event logic ...
        return Task.CompletedTask;
    }
}

// Program.cs
builder.Services.AddScoped<IEventHandler<OrderCreated>, OrderCreatedHandler>();
```

---

## English

### Description

This extension provides an event-driven layer for microservices communication. Using this module, services can publish events without direct dependencies, and other services can subscribe to these events.

### Features

- Publish/Subscribe pattern for loosely-coupled service communication
- RabbitMQ support via MessagingProvider
- In-Memory mode for development and testing
- Retry mechanism for failed publishes
- CorrelationId for distributed tracing
- Persistent message support

### Installation

#### 1. Add to Solution

```bash
dotnet sln add shared/EventBus/EventBus.csproj
dotnet sln add shared/EventBus.Events/EventBus.Events.csproj
```

#### 2. Add Reference to Project

```bash
# For publishing events
dotnet add <YourService>.Application reference shared/EventBus/EventBus.csproj
dotnet add <YourService>.Application reference shared/EventBus.Events/EventBus.Events.csproj
```

#### 3. Configuration in `appsettings.json`

```json
{
  "EventBus": {
    "Enabled": true,
    "DefaultExchange": "onlineshop.events",
    "ExchangeType": "topic",
    "PersistentMessages": true,
    "RoutingKeyPrefix": "event",
    "MaxRetryCount": 3,
    "RetryDelayMs": 1000
  }
}
```

#### 4. Register in `Program.cs`

```csharp
using EventBus;
using MessagingExtension;

var builder = WebApplication.CreateBuilder(args);

// First add MessagingProvider (for RabbitMQ)
builder.Services.AddMessagingExtension(builder.Configuration);

// Then add EventBus
builder.Services.AddEventBusExtension(builder.Configuration);
```

### Usage

#### Publishing an Event

```csharp
using EventBus.Abstractions;
using EventBus.Events.Order;

public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, OrderDto>
{
    private readonly IEventBus _eventBus;

    public CreateOrderCommandHandler(IEventBus eventBus)
    {
        _eventBus = eventBus;
    }

    public async Task<OrderDto> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        // ... create order logic ...

        // Publish event
        await _eventBus.PublishAsync(new OrderCreated
        {
            OrderId = order.Id,
            OrderNumber = order.Number,
            CustomerId = order.CustomerId,
            TotalAmount = order.TotalAmount,
            ItemCount = order.Items.Count,
            OrderDate = DateTimeOffset.UtcNow,
            CurrencyId = order.CurrencyId,
            TriggeredBy = request.UserId,
            CorrelationId = Activity.Current?.Id
        }, cancellationToken);

        return Map(order);
    }
}
```

#### Handling an Event

In the current version, EventBus itself consumes events from RabbitMQ, and the receiving service only needs to register handlers. Enable the consumer in `appsettings.json`, then register `IEventHandler<TEvent>` implementations in DI.

Example settings:

```json
{
  "EventBus": {
    "Enabled": true,
    "ConsumerEnabled": true,
    "ConsumerQueue": "orderservice.eventbus",
    "ConsumerPrefetchCount": 10
  }
}
```

Pub/Sub note:
- For fan-out behavior across multiple services, each service must use its own `ConsumerQueue` value (for example `didarsync-service.eventbus` and `invoice-service.eventbus`).
- If two services share one queue name, RabbitMQ treats them as competing consumers and each message is delivered to only one of them.

Then register handlers:

```csharp
using EventBus.Abstractions;
using EventBus.Events.Order;

public sealed class OrderCreatedHandler : IEventHandler<OrderCreated>
{
    private readonly ILogger<OrderCreatedHandler> _logger;

    public OrderCreatedHandler(ILogger<OrderCreatedHandler> logger)
    {
        _logger = logger;
    }

    public Task HandleAsync(OrderCreated @event, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Order created: {OrderId}", @event.OrderId);
        // ... handle event logic ...
        return Task.CompletedTask;
    }
}

// Program.cs
builder.Services.AddScoped<IEventHandler<OrderCreated>, OrderCreatedHandler>();
```

### Event Routing

Events are routed using the pattern: `event.{service}.{eventtype}`

Examples:

- `event.orderservice.ordercreated`
- `event.paymentservice.paymentsucceeded`
- `event.identityservice.usercreated`

### Available Events

| Service             | Events                                                                                                                                     |
| ------------------- | ------------------------------------------------------------------------------------------------------------------------------------------ |
| IdentityService     | UserCreated, UserLoggedIn, UserLoggedOut, TokenRefreshed, UserRoleAssigned, RoleCreated, SessionRevoked |
| CustomerService     | CustomerCreated, CustomerUpdated, AddressAdded, PhoneAdded, CustomerCategoryCreated                               |
| CatalogService      | ItemCreated, ItemUpdated, PriceChanged, StockChanged, LowStockAlert                                               |
| BasketService       | BasketCreated, BasketItemAdded, BasketCheckedOut, CouponApplied                                                        |
| OrderService        | OrderCreated, OrderUpdated, OrderClosed, OrderDeleted                                                                  |
| InvoiceService      | InvoiceCreated, InvoicePaid, ReceiptAdded                                                                                   |
| PaymentService      | PaymentStarted, PaymentSucceeded, PaymentFailed, RefundCompleted                                                       |
| NotificationService | SmsSent, EmailSent, PushNotificationSent                                                                                    |
| OtpService          | OtpRequested, OtpVerified, OtpVerificationFailed                                                                            |

### Testing with In-Memory EventBus

```csharp
// In tests, use AddInMemoryEventBus
services.AddInMemoryEventBus(configuration);

// Later, retrieve published events for verification
var eventBus = serviceProvider.GetRequiredService<IEventBus>() as InMemoryEventBus;
var publishedEvents = eventBus!.PublishedEvents;
Assert.Contains(publishedEvents, e => e is OrderCreated);
```
## Purpose
This document exists to provide actionable, up-to-date guidance for this component.

## Scope
This document covers operational usage, maintenance expectations, and integration boundaries.

## Prerequisites
- Required runtime dependencies are installed.
- Required environment values are configured.
- Required access permissions are available.

## Configuration
- Keep runtime-sensitive values in real/main environment files.
- Keep version values synchronized between project version source and main environment.

## Run / Usage
- Follow the commands and workflows already documented in this file.
- Use repository scripts where available.

## Validation / Verification
- Validate behavior with existing test/health-check commands.
- Validate docs quality with: `scripts/docs/audit.sh`.

## Troubleshooting
- Check service logs and recent config/version changes.
- Re-verify main environment values before rollback decisions.

## Change Log
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership
- Owner: Platform Engineering
