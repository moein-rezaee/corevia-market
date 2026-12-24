[فارسی](./PAYMENT_STATUS_AUDIT.fa.md)



---


|--------|--------|---------|

---


### Gap #1: VerifyPaymentCommandHandler - Missing Orchestration ❌


```csharp
public async Task<Unit> Handle(VerifyPaymentCommand request, ...)
{
    // 1. ✅ Verify with gateway
    // 2. ✅ Update Payment.Status
    // 3. ❌ NO OrderService call
    // 4. ❌ NO InvoiceService call
}
```


---

### Gap #2: UpdateOrderCommand Handler - NotImplementedFeature ❌


```csharp
public async Task<OrderDto> Handle(UpdateOrderCommand request, ...)
{
    throw new NotImplementedFeatureException("...");
}
```


- Draft (1)
- PendingPayment (2)
- PaymentFailed (3)
- Cancelled (5)

---

### Gap #3: CreateInvoiceBasedOnOrderCommandHandler - NotImplementedFeature ❌


```csharp
public async Task<InvoiceDto> Handle(CreateInvoiceBasedOnOrderCommand request, ...)
{
    throw new NotImplementedFeatureException("Creating invoices based on orders is not implemented yet.");
}
```


---


### 1. PaymentService - Payment Flow ✅

```csharp
✅ Payment entity + repository       → Database operations
✅ PaymentStatus enum                → Created, PendingVerification, Succeeded, Failed, Cancelled
```


```csharp
✅ Order entity                      → Database entity
✅ OrderStatus enum                  → Draft, PendingPayment, Paid, Cancelled
✅ Order items tracking             → Items collection
✅ AddressId, DeliveryMethod, etc    → Fields exist
```

### 3. InvoiceService - Command Framework ✅

```csharp
✅ CreateInvoiceBasedOnOrderCommand  → Framework ready
✅ Invoice entity                    → Database entity
✅ InvoiceDto                        → Contract defined
✅ SepidarGateway integration        → Ready to call /v1/api/Invoices/
```

### 4. SepidarGateway - Invoice API ✅

```
✅ POST /v1/api/Invoices/
   Input:  { GUID, CurrencyRef, CustomerRef, AddressRef, Items[], ... }
   Output: { InvoiceID, Number, Date, ... }

✅ GET /v1/api/Invoices/{Id}
✅ GET /v1/api/Invoices/
```

### 5. Frontend ✅

```
✅ pages/cart
✅ pages/checkout/callback
✅ pages/orders/[id]
✅ useCart composable (all methods)
✅ All UI components
```

---


```


3. ✅ User pays at bank

4. ✅ Bank → Callback to PaymentService → VerifyPaymentCommand

5. ❌ PROBLEM:

6. ❌ Result:
   - Payment: SUCCEEDED ✅
   - Basket: CLEARED ✅
   
   → **INCONSISTENT STATE**
```

---

## 📋 Implementation Roadmap

### Phase 1: OrderService - Update Status Handler (1-2 hours)


```csharp
// TODO: Replace NotImplementedFeatureException with:

public sealed class UpdateOrderCommandHandler : IRequestHandler<UpdateOrderCommand, OrderDto>
{
    private readonly IOrderRepository _repository;
    private readonly IMapper _mapper;
    
    public async Task<OrderDto> Handle(UpdateOrderCommand request, CancellationToken ct)
    {
        // 1. Get Order
        var order = await _repository.GetByIdAsync(request.Id, ct);
        if (order == null)
            throw new NotFoundException(nameof(Order), request.Id);
        
        // 2. Update fields
        if (request.AddressId.HasValue) order.AddressId = request.AddressId;
        if (request.DeliveryMethodId.HasValue) order.DeliveryMethodId = request.DeliveryMethodId;
        if (request.PaymentMethodId.HasValue) order.PaymentMethodId = request.PaymentMethodId;
        if (request.TotalAmount.HasValue) order.TotalAmount = request.TotalAmount.Value;
        
        // 3. Persist
        await _repository.UpdateAsync(order, ct);
        
        // 4. Return
        return _mapper.Map<OrderDto>(order);
    }
}
```

```csharp
public sealed record UpdateOrderStatusCommand(string OrderId, OrderStatus Status) 
    : IRequest<OrderDto>;
```

---

### Phase 2: InvoiceService - CreateFromOrder Handler (2-3 hours)


```csharp
public sealed class CreateInvoiceBasedOnOrderCommandHandler 
    : IRequestHandler<CreateInvoiceBasedOnOrderCommand, InvoiceDto>
{
    private readonly IOrderRepository _orderRepository;
    private readonly ISepidarClient _sepidarClient;
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IMapper _mapper;
    
    public async Task<InvoiceDto> Handle(CreateInvoiceBasedOnOrderCommand request, CancellationToken ct)
    {
        // 1. Get Order from OrderService
        var order = await _orderRepository.GetByIdAsync(request.OrderId, ct);
        if (order == null)
            throw new NotFoundException(nameof(Order), request.OrderId);
        
        // 2. Map Order → Sepidar Invoice Request
        var sepidarRequest = new CreateSepidarInvoiceRequest
        {
            GUID = order.Id,
            CurrencyRef = order.CurrencyId,
            CustomerRef = order.SepidarCustomerId,  // Resolved from cache
            AddressRef = order.SepidarAddressId,    // Resolved from cache
            SaleTypeRef = order.SaleTypeId,
            Price = order.Price,
            Discount = order.Discount,
            Tax = order.Tax,
            Items = order.Items.Select(x => new InvoiceItem
            {
                ItemRef = x.SepidarItemId,
                Quantity = x.Quantity,
                UnitPrice = x.UnitPrice,
                Discount = x.Discount
            }).ToList()
        };
        
        // 3. Call SepidarGateway
        var sepidarResponse = await _sepidarClient.CreateInvoiceAsync(sepidarRequest, ct);
        
        // 4. Create Invoice in local DB
        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            SepidarInvoiceId = sepidarResponse.InvoiceID,
            SepidarInvoiceNumber = sepidarResponse.Number,
            Status = InvoiceStatus.Registered,
            Amount = sepidarResponse.NetPrice,
            CreatedAt = DateTime.UtcNow
        };
        
        await _invoiceRepository.CreateAsync(invoice, ct);
        
        // 5. Return
        return _mapper.Map<InvoiceDto>(invoice);
    }
}
```

---

### Phase 3: PaymentService - Add Orchestration (2-3 hours)


```csharp
public sealed class VerifyPaymentCommandHandler : IRequestHandler<VerifyPaymentCommand, Unit>
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IPaymentGatewayFactory _gatewayFactory;
    private readonly HttpClient _httpClient;                     // For downstream calls
    private readonly ILogger<VerifyPaymentCommandHandler> _logger;
    
    public async Task<Unit> Handle(VerifyPaymentCommand request, CancellationToken ct)
    {
        // 1. Get Payment
        var payment = await _paymentRepository.GetByIdAsync(request.PaymentId, ct);
        if (payment == null)
            throw new NotFoundException(nameof(Payment), request.PaymentId);
        
        // 2. Check idempotency
        if (payment.Status != PaymentStatus.Created)
            return Unit.Value;  // Already verified
        
        // 3. Verify with gateway
        var gateway = _gatewayFactory.Get(payment.Provider);
        var verifyResult = await gateway.VerifyAsync(payment, request.ReferenceNumber, ct);
        
        // 4. Update Payment status
        payment.Status = verifyResult.IsSuccess 
            ? PaymentStatus.Succeeded 
            : PaymentStatus.Failed;
        payment.ProviderTrackingCode = verifyResult.TrackingCode;
        await _paymentRepository.UpdateAsync(payment, ct);
        
        // 5. ✅ NEW: If payment succeeded and there's an order, update it
        if (payment.Status == PaymentStatus.Succeeded && payment.OrderId.HasValue)
        {
            try
            {
                var updateOrderRequest = new StringContent(
                    JsonSerializer.Serialize(new { status = OrderStatus.Paid }),
                    Encoding.UTF8,
                    "application/json"
                );
                
                var response = await _httpClient.PutAsync(
                    $"http://order-service:5271/v1/api/Orders/{payment.OrderId}/Status",
                    updateOrderRequest,
                    ct
                );
                
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Failed to update order {OrderId} status: {StatusCode}",
                        payment.OrderId,
                        response.StatusCode
                    );
                }
                
                // 6. ✅ NEW: If delivery method is CodPost, create invoice
                if (ShouldCreateInvoice(payment.OrderId.Value))  // Fetch from OrderService
                {
                    var createInvoiceRequest = new StringContent(
                        JsonSerializer.Serialize(new { orderId = payment.OrderId.Value }),
                        Encoding.UTF8,
                        "application/json"
                    );
                    
                    var invoiceResponse = await _httpClient.PostAsync(
                        $"http://invoice-service:5272/v1/api/Invoices/FromOrder",
                        createInvoiceRequest,
                        ct
                    );
                    
                    if (invoiceResponse.IsSuccessStatusCode)
                    {
                        var invoiceContent = await invoiceResponse.Content.ReadAsStringAsync(ct);
                        var invoiceDto = JsonSerializer.Deserialize<InvoiceDto>(invoiceContent);
                        payment.InvoiceId = invoiceDto.Id;
                        await _paymentRepository.UpdateAsync(payment, ct);
                    }
                    else
                    {
                        _logger.LogWarning(
                            "Failed to create invoice for order {OrderId}: {StatusCode}",
                            payment.OrderId,
                            invoiceResponse.StatusCode
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating order or creating invoice after payment");
                // Continue - payment is verified, just log the error
            }
        }
        
        return Unit.Value;
    }
    
    private bool ShouldCreateInvoice(string orderId)
    {
        // TODO: Call OrderService to get delivery method
        // return order.DeliveryMethod == DeliveryMethod.CodPost;
        return true;  // Placeholder
    }
}
```

---

### Phase 4: BasketService - Checkout Integration (1-2 hours)


```csharp
public sealed class CheckoutCommandHandler : IRequestHandler<CheckoutCommand, CheckoutResultDto>
{
    private readonly IBasketRepository _basketRepository;
    private readonly HttpClient _httpClient;
    private readonly ILogger<CheckoutCommandHandler> _logger;
    
    public async Task<CheckoutResultDto> Handle(CheckoutCommand request, CancellationToken ct)
    {
        // 1. Get Basket
        var basket = await _basketRepository.GetByIdAsync(request.BasketId, ct);
        
        // 2. Create Order
        var createOrderRequest = new CreateOrderRequest
        {
            UserId = request.UserId,
            AddressId = request.AddressId,
            DeliveryMethodId = request.DeliveryMethodId,
            PaymentMethodId = request.PaymentMethodId,
            Items = basket.Items.Select(x => new CreateOrderItemDto
            {
                ItemId = x.ItemId,
                Quantity = x.Quantity,
                Price = x.Price
            }).ToList()
        };
        
        var orderResponse = await _httpClient.PostAsJsonAsync(
            "http://order-service:5271/v1/api/Orders",
            createOrderRequest,
            ct
        );
        
        var orderDto = await orderResponse.Content.ReadAsAsync<OrderDto>(ct);
        
        // 3. If payment method requires payment, start payment
        if (IsPaidPaymentMethod(request.PaymentMethodId))
        {
            var startPaymentRequest = new StartPaymentRequest
            {
                OrderId = orderDto.Id,
                UserId = request.UserId,
                Amount = orderDto.TotalAmount,
                Provider = PaymentProvider.Sep,
                CallbackUrl = request.ReturnUrl
            };
            
            var paymentResponse = await _httpClient.PostAsJsonAsync(
                "http://payment-service:5273/v1/api/Payment",
                startPaymentRequest,
                ct
            );
            
            var paymentDto = await paymentResponse.Content.ReadAsAsync<PaymentStartResultDto>(ct);
            
            // Clear basket after successful order creation
            await _basketRepository.DeleteAsync(request.BasketId, ct);
            
            return new CheckoutResultDto
            {
                OrderId = orderDto.Id,
                PaymentRequired = true,
                RedirectUrl = paymentDto.RedirectUrl,
                Message = "Please complete payment"
            };
        }
        else
        {
            // Cash on delivery - no payment needed
            // Clear basket
            await _basketRepository.DeleteAsync(request.BasketId, ct);
            
            return new CheckoutResultDto
            {
                OrderId = orderDto.Id,
                PaymentRequired = false,
                Message = "Order created successfully"
            };
        }
    }
    
    private bool IsPaidPaymentMethod(int paymentMethodId)
    {
        return paymentMethodId == (int)PaymentMethod.OnlinePayment;
    }
}
```

---


### Q1: Basket State Recovery

**OPTIONS**:
```
A) Restore from Order.Items

B) New Order per retry

C) Temporary Cart Reference
```

### Q2: Conditional Invoice Creation

```
CURRENT LOGIC (from architecture):
- DeliveryMethod=PayInStore → No invoice

VALIDATION: Is this correct per business rules?
```

### Q3: Order.DeliveryMethod / Order.PaymentMethod

```
Current Order fields:
✅ AddressId, SaleTypeId, CurrencyId
❓ DeliveryMethodId, PaymentMethodId (exist?)
```

---

## 📊 Progress Matrix

| Task | Status | Owner | ETA |
|------|--------|-------|-----|
| **TOTAL** | | | ~9-14h |

---

## 🔐 Production Readiness Checklist

- [ ] Idempotent payment verification (already done)
- [ ] No secrets in logs
- [ ] HttpClient timeout configured
- [ ] Retry logic for downstream calls (Polly)
- [ ] Circuit breaker for service failures
- [ ] Orphaned order cleanup job
- [ ] Payment timeout handling (e.g., if user leaves bank page)
- [ ] Card number masking in logs
- [ ] Test with real Sep gateway in staging

---


1. ✍️ **Basket recovery strategy**: A) Restore from Order / B) New Order / C) Cart Reference?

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
