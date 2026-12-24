[فارسی](./COUPLING_SOLUTIONS_COMPARISON.fa.md)

# Coupling Solutions Comparison

## Purpose
Compare solution patterns for reducing cross-service coupling and choose a target architecture.

## Scope
- Sync direct-call model
- Webhook callback model
- Event-driven pub/sub model

## Prerequisites
- Read [COUPLING_ANALYSIS.md](./COUPLING_ANALYSIS.md) first.
- Familiarity with event-driven architecture trade-offs.

## Configuration
- This comparison pairs with [COUPLING_SOLUTIONS_COMPARISON.fa.md](./COUPLING_SOLUTIONS_COMPARISON.fa.md).
- Code snippets are conceptual and should be adapted per service boundary.

## Run / Usage
- Use this document during architecture decision and refactoring planning.
- Align chosen pattern with service specs and acceptance criteria.

## Validation / Verification
- Validate selected approach against failure scenarios and ownership boundaries.
- Ensure resulting contracts are reflected in service/global specs.

## Troubleshooting
- If trade-offs become outdated, revise this comparison with current constraints.
- Keep English and Persian versions synchronized in the same change.

## Change Log
- 2026-04-12: Added standard documentation sections for governance compliance.

## Ownership
- Platform Engineering

**Date:** 2026-03-29

---

## 3 رویکرد برای رفع Coupling

### ❌ **1. Current State: Sync Direct Call (BAD)**

```csharp
// PaymentService
public async Task HandleVerifyAsync(Payment payment)
{
    var result = await _gatewayService.VerifyAsync(payment);
    if (result.Success)
    {
        // ❌ PaymentService knows OrderService exists
        await _orderServiceClient.UpdateOrderStatusAsync(orderId, 3);
        
        // ❌ PaymentService knows InvoiceService exists
        await _invoiceServiceClient.CreateInvoiceAsync(orderId);
    }
}
```

**مشکلات:**
```
PaymentService ────→ (knows) ────→ OrderService
                     (knows)
                     └────→ InvoiceService

Coupling Level: 🔴 ULTRA-TIGHT

Problems:
- OrderService down? → PaymentService blocks
- InvoiceService down? → PaymentService blocks
- OrderService changes endpoint? → PaymentService breaks
- PaymentService responsible for Order/Invoice orchestration
```

---

### 🟡 **2. Webhook: Pull-Based Callback (BETTER BUT STILL COUPLED)**

```csharp
// OrderService (registers webhook)
public class OrderServiceConfiguration
{
    public string PaymentSuccessWebhookUrl { get; set; } 
        = "https://order-service/api/Payment/Success";
}

// PaymentService (knows about webhook)
public class PaymentVerifyHandler
{
    private readonly WebhookRegistry _webhookRegistry;
    
    public async Task HandleVerifyAsync(Payment payment)
    {
        var result = await _gatewayService.VerifyAsync(payment);
        if (result.Success)
        {
            // PaymentService calls OrderService webhook
            var webhookUrl = _webhookRegistry.GetOrderSuccessUrl();
            await _httpClient.PostAsync(webhookUrl, new { orderId = payment.OrderId });
            
            // Same for InvoiceService
            var invoiceWebhookUrl = _webhookRegistry.GetInvoiceCreateUrl();
            await _httpClient.PostAsync(invoiceWebhookUrl, new { orderId = payment.OrderId });
        }
    }
}

// OrderService (receives webhook)
[HttpPost("/api/Payment/Success")]
public async Task OnPaymentSuccessAsync(PaymentSuccessNotification notification)
{
    await _orderService.UpdateStatusAsync(notification.OrderId, 3);
}
```

**مشکلات:**
```
PaymentService ────→ (knows webhook URL) ────→ OrderService
                     (knows webhook URL)
                     └────→ InvoiceService

Coupling Level: 🟡 STILL TIGHT (Reverse coupling)

Problems:
- PaymentService STILL knows OrderService webhook URL
- PaymentService STILL responsible for calling OrderService
- PaymentService STILL responsible for calling InvoiceService
- OrderService must expose webhook endpoint (leaks internal handle)
- Multiple services → Multiple webhooks to register → PaymentService complex
- If OrderService changes webhook URL → PaymentService breaks
- Retry logic? → PaymentService handles it (added complexity)
- No central orchestration logic

Advantages:
- ✅ OrderService can be moved to different host (webhook URL configuration)
- ✅ Non-blocking (webhook is async HTTP call)
- ✅ Order/Invoice logic in their own services (not in PaymentService)

Trade-offs:
- Still pulling instead of pushing
- PaymentService still coupled to knowing about Order/Invoice webhooks
- Still PaymentService's responsibility to call them
```

**Webhook Example Flow:**
```
1. PaymentService verifies payment
   └─ Success!
   
2. PaymentService calls: POST OrderService/webhook/payment-success
   └─ OrderService.UpdateStatus(3)
   └─ Returns 200
   
3. PaymentService calls: POST InvoiceService/webhook/create-invoice
   └─ InvoiceService.CreateInvoice()
   └─ Returns 200

4. PaymentService marks payment done

Problem: If step 3 fails → PaymentService must retry
         If step 2 times out → Invoice never created
         PaymentService must handle all failure scenarios
```

---

### ✅ **3. Event-Driven: Pub/Sub (BEST - LOOSELY COUPLED)**

```csharp
// PaymentService (publishes event)
public class PaymentVerifyHandler : IRequestHandler<VerifyPaymentCommand>
{
    private readonly IEventBus _eventBus;
    
    public async Task<Unit> Handle(VerifyPaymentCommand request)
    {
        var result = await _gatewayService.VerifyAsync(payment);
        if (result.Success)
        {
            // ✅ PaymentService doesn't know who's interested
            // ✅ PaymentService doesn't know OrderService or InvoiceService
            await _eventBus.PublishAsync(new PaymentSucceeded
            {
                PaymentId = payment.Id,
                OrderId = payment.OrderId,
                Amount = payment.Amount,
                Timestamp = DateTime.UtcNow
            });
        }
    }
}

// OrderService (subscribes independently)
public class PaymentSucceededEventHandler : IEventHandler<PaymentSucceeded>
{
    private readonly IOrderService _orderService;
    
    public async Task HandleAsync(PaymentSucceeded @event)
    {
        var order = await _orderService.GetByIdAsync(@event.OrderId);
        order.Status = OrderStatus.Confirmed;
        await _orderService.UpdateAsync(order);
    }
}

// InvoiceService (subscribes independently)
public class PaymentSucceededEventHandler : IEventHandler<PaymentSucceeded>
{
    private readonly IInvoiceService _invoiceService;
    
    public async Task HandleAsync(PaymentSucceeded @event)
    {
        await _invoiceService.CreateAsync(new CreateInvoiceRequest
        {
            OrderId = @event.OrderId
        });
    }
}
```

**مزیت‌ها:**
```
PaymentService ────→ (publishes event) ────┐
                                            ├─→ Event Bus ←─┬─ OrderService
                                            │              ├─ InvoiceService
                                            │              └─ OtherServices
                                            └─ (knows nothing)

Coupling Level: 🟢 DECOUPLED

Problems:
- ✅ PaymentService doesn't know OrderService exists
- ✅ PaymentService doesn't know InvoiceService exists
- ✅ OrderService can fail independently (PaymentService unaware)
- ✅ New services can subscribe (PaymentService unaware)
- ✅ Services can be deployed/updated independently
- ✅ Built-in retry (Event Bus handles it)
- ✅ Built-in ordering (if using ordered queue like SQS FIFO)

Features:
- Automatic discovery (who cares about PaymentSucceeded?)
- Composable (can add new handlers without changing PaymentService)
- Testable (mock event bus)
- Scalable (async, non-blocking)
- Replayable (can reprocess events)
```

**Event-Driven Flow:**
```
1. PaymentService verifies payment
   └─ Success!
   
2. PaymentService publishes: PaymentSucceeded { orderId, amount }
   └─ Returns immediately (async)
   
3. Event Bus routes to subscribers:
   ├─ OrderService subscriber processes
   │  └─ Updates Order.Status = 3
   ├─ InvoiceService subscriber processes
   │  └─ Creates Invoice
   └─ NotificationService subscriber processes
      └─ Sends SMS to customer

4. Each runs async independently

If OrderService fails:
   - RetrryPolicy in Event Bus retries
   - PaymentService doesn't care
   - Other services still process
```

---

## 📊 Comparison Matrix

| Aspect | Sync Call | Webhook | Event-Driven |
|--------|-----------|---------|--------------|
| **Coupling** | 🔴 Tight | 🟡 Reverse Tight | 🟢 Loose |
| **Blocking** | ✅ Yes (bad) | ❌ No (good) | ❌ No (good) |
| **PaymentService knows Order** | ✅ knows | ✅ knows URL | ❌ doesn't know |
| **PaymentService knows Invoice** | ✅ knows | ✅ knows URL | ❌ doesn't know |
| **Failure handling** | ❌ PaymentService | 🟡 PaymentService retry | ✅ Event Bus retry |
| **New subscriber added** | ❌ Requires code change | 🟡 Add webhook registration | ✅ Just subscribe |
| **Timeout cascade** | ✅ happens | 🟡 can happen | ❌ no cascade |
| **Testing** | ❌ Hard (dependencies) | 🟡 Moderate | ✅ Easy (mock bus) |
| **Deployment independent** | ❌ No | 🟡 Partial | ✅ Yes |
| **Complexity** | ✅ Simple | 🟡 Moderate | 🟠 Higher |
| **Infrastructure** | ❌ None | ❌ None | ✅ Event Bus (RabbitMQ, etc) |

---

## 🎯 Recommendation

### Webhook میتونه کمک کند اما:

```
WEBHOOK:
Pros:
  ✅ Non-blocking
  ✅ Async HTTP callbacks
  ✅ Better than sync calls

Cons:
  ❌ PaymentService STILL orchestrates
  ❌ PaymentService knows 2+ services (complexity)
  ❌ PaymentService must register/manage webhooks
  ❌ Still coupled by knowledge
  ❌ RetryLogic scattered
  ❌ Hard to add new webhook handlers
```

### Event-Driven:
```
Pros:
  ✅ Completely decoupled
  ✅ PaymentService knows nothing about others
  ✅ Scalable (add handlers without changing PaymentService)
  ✅ Centralized retry logic (Event Bus)
  ✅ Easy to test
  ✅ Can replay/reorder events

Cons:
  ❌ Need message broker infrastructure
  ❌ Learning curve (async patterns)
  ❌ Slightly higher complexity initially
```

---

## Hybrid Approach (Webhook + Eventual Event-Driven Upgrade)

You can use **webhooks as intermediate step**:

1. **Phase 1:** Implement webhooks (decouples from sync)
2. **Phase 2:** Add Event Bus infrastructure (RabbitMQ, etc)
3. **Phase 3:** Migrate webhooks to event subscribers

---

## ✅ Short Answer

**Can you solve with webhooks?**
- ✅ Better than sync calls (non-blocking)
- 🟡 Still coupled (PaymentService knows webhook URLs)
- ❌ Not ideal compared to Event-Driven

**Best practice:**
- Use **Event-Driven** (publish events, don't know subscribers)
- Or intermediate: **Webhooks** (less coupling than sync, but still some)
