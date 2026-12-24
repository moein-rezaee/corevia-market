[فارسی](./PAYMENT_SERVICE_STATUS.fa.md)



---


### 1. **Domain Layer**
```csharp
✅ Payment aggregate entity
✅ PaymentStatus enum (Created, PendingVerification, Succeeded, Failed, Cancelled)
✅ IPaymentGateway port (abstract interface)
✅ IPaymentRepository port
✅ IPaymentGatewayFactory (provider resolution)
```

### 2. **API Endpoints**
```
✅ POST /v1/api/Payment                 → Start payment
✅ POST /v1/api/Payment/Verify          → Manual verify (SuperAdmin)
✅ POST /v1/api/Payment/Callback/Sep    → Gateway callback (Anonymous)
✅ POST /v1/api/Payment/Refund          → Refund (409 NotSupported)
✅ GET /v1/api/Payment/{id}             → Get payment
✅ GET /v1/api/Payment/Paged            → List payments
✅ GET /v1/api/Me/Payments              → My payments (paged)
✅ GET /v1/api/Me/Payments/{id}         → My payment by ID
```

### 3. **Sep Gateway Integration**
```csharp
✅ SepPaymentGateway implementation
✅ Token-based authentication
✅ Payment start (request generation)
✅ Payment verify (response verification)
✅ Double-verification prevention (idempotent)
✅ Security: secrets from env only
✅ Amount validation (1K - 500B Rials)
✅ Callback validation (State=OK, RefNum present)
```

### 4. **Infrastructure**
```csharp
✅ PostgreSQL database (paymentdb)
✅ EF Core repository pattern
✅ Payment entity mapping
✅ MediatR CQRS handlers
✅ FluentValidation validators
✅ Error handling (ErrorHandling.Core)
```

### 5. **Commands/Handlers**
```
✅ StartPaymentCommand + Handler
✅ VerifyPaymentCommand + Handler (partial)
✅ RefundPaymentCommand + Handler (501)
```

### 6. **Queries/Handlers**
```
✅ GetPaymentByIdQuery + Handler
✅ GetPaymentsPagedQuery + Handler
```

---


### 1. **VerifyPaymentCommandHandler - Missing Orchestration** 🚨
```csharp
❌ Does NOT call OrderService.UpdateStatus()
❌ Does NOT call InvoiceService.CreateFromOrder()
❌ Does NOT check Order.DeliveryMethod for conditional invoice creation
❌ Does NOT handle downstream service failures

Current state:
┌─────────────────────────────────────┐
│ PaymentService.Verify               │
│ ✅ Verify with gateway              │
│ ✅ Update Payment.Status            │
│ ❌ Stop here (missing downstream)   │
└─────────────────────────────────────┘

Required state:
┌─────────────────────────────────────┐
│ PaymentService.Verify               │
│ ✅ Verify with gateway              │
│ ✅ Update Payment.Status            │
│ ❌ Call OrderService.UpdateStatus   │
│ ❌ Call InvoiceService.CreateFromOrder (conditional)
└─────────────────────────────────────┘
```

**File**: `PaymentService.Application/Features/Payments/Commands/Verify/VerifyPaymentCommandHandler.cs`

### 2. **HTTP Client Integration - Missing** 🚨
```csharp
❌ No HttpClient setup for downstream service calls
❌ No dependency injection for OrderService client
❌ No dependency injection for InvoiceService client
❌ No service configuration for base URLs
```

**Need**:
```csharp
// In PaymentService.Infrastructure/DependencyInjection.cs
services.AddHttpClient<IOrderServiceClient>(...)
services.AddHttpClient<IInvoiceServiceClient>(...)

// In PaymentService.Application
public interface IOrderServiceClient
{
    Task UpdateStatusAsync(string orderId, OrderStatus status);
}

public interface IInvoiceServiceClient
{
    Task<InvoiceDto> CreateFromOrderAsync(string orderId);
}
```

### 3. **StartPaymentCommand - Missing OrderId Mapping** 🚨
```csharp
Payment entity:

Problem:
- When payment is verified, we need to know which Order to update
- Currently only invoiceId is stored, but Order needs updating FIRST
- Invoice only created AFTER Order confirmation

Solution needed:
Add orderId to Payment entity and StartPaymentCommand
```

### 4. **No Me/Orders Endpoint** 
```csharp
❌ Frontend cannot fetch user's order history directly
❌ Must implement MePaymentsController properly (exists but limited)

Should have:
GET /v1/api/Me/Payments/{paymentId}/Order
or integration through OrderService.Me endpoint
```

---


### Issue #1: VerifyPaymentCommandHandler Orchestration

**Current Code**:
```csharp
public async Task<VerifyPaymentResultDto> Handle(VerifyPaymentCommand request, CancellationToken cancellationToken)
{
    var payment = await _paymentRepository.GetByIdAsync(request.PaymentId, cancellationToken);
    
    // Already verified - return existing result
    if (payment.Status != PaymentStatus.Created)
        return new VerifyPaymentResultDto(success: true, ...);
    
    // Verify with gateway
    var verifyResult = await _gateway.VerifyAsync(payment, request.ReferenceNumber);
    
    // Update payment status
    payment.Status = verifyResult.IsSuccess 
        ? PaymentStatus.Succeeded 
        : PaymentStatus.Failed;
    
    await _paymentRepository.UpdateAsync(payment, cancellationToken);
    
    // ❌ MISSING:
    // if (payment.Status == PaymentStatus.Succeeded && payment.OrderId.HasValue)
    // {
    //     await _orderServiceClient.UpdateStatusAsync(
    //         payment.OrderId.Value, 
    //         OrderStatus.Confirmed);
    //     
    //     if (shouldCreateInvoice(order))
    //     {
    //         await _invoiceServiceClient.CreateFromOrderAsync(payment.OrderId.Value);
    //     }
    // }
    
    return new VerifyPaymentResultDto(...);
}
```

**Impact**:
- Payment succeeds but Order stays PENDING forever
- Invoice never created for CodPost orders
- No status update to OrderService
- Business flow breaks

---

### Issue #2: Missing Payment Entity Fields

**Current**:
```csharp
public class Payment
{
    public Guid Id { get; set; }
    public Guid InvoiceId { get; set; }  // ✅ To InvoiceService
    public string UserId { get; set; }   // ✅ To IdentityService
    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; }
    public PaymentProvider Provider { get; set; }
    public string? ProviderTrackingCode { get; set; }
    // ❌ Missing: OrderId (string?)
}
```

**Required**:
```csharp
public Guid? OrderId { get; set; }  // ← ADD THIS
```

---

### Issue #3: Missing Configuration

**In appsettings.json:**
```json
"HttpClientRest": {
  "TimeoutSeconds": 30,
  "RetryCount": 3,
  "RetryBaseDelayMilliseconds": 100
},
"OrderService": {
  "BaseUrl": "${ORDER_SERVICE_BASE_URL}"
},
"InvoiceService": {
  "BaseUrl": "${INVOICE_SERVICE_BASE_URL}"
}
```

**In .env:**
```
ORDER_SERVICE_BASE_URL=http://order-service:5271
INVOICE_SERVICE_BASE_URL=http://invoice-service:5272
```

---


### Priority 1 (Critical - 4-6 hours)
- [ ] Add `OrderId` to Payment entity + migration
- [ ] Create `IOrderServiceClient` interface
- [ ] Create `IInvoiceServiceClient` interface
- [ ] Implement HTTP client integration
- [ ] Update `VerifyPaymentCommandHandler` with orchestration logic
- [ ] Add downstream error handling

### Priority 2 (Important - 2-3 hours)
- [ ] Update `StartPaymentCommand` to accept `orderId`
- [ ] Add `OrderId` validation in validators
- [ ] Test complete flow end-to-end
- [ ] Add idempotency for repeated verifications

### Priority 3 (Nice to Have - 1-2 hours)
- [ ] Refund implementation (currently 501)
- [ ] Improve error messages and logging
- [ ] Add monitoring/metrics

---


```csharp
[x] Payment entity + repository
[x] PaymentStatus enum
[x] Sep gateway integration
[x] API endpoints
[x] Start/Verify/Callback flow (basic)
[ ] Add OrderId to Payment entity
[ ] Create service clients (OrderService, InvoiceService)
[ ] Implement downstream calls in VerifyHandler
[ ] Add error handling and retry logic
[ ] Database migration for OrderId column
[ ] Integration tests
[ ] Documentation update
```

---


---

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
