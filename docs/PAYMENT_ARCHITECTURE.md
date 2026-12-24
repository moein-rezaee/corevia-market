[فارسی](./PAYMENT_ARCHITECTURE.fa.md)



---


|-----------|-------|------|--------|
| **OrderService.CreateFromBasket** | ❌ Unknown | 0% | Need to check if exists |
| **OrderService.UpdateStatus** | ❌ Unknown | 0% | Need to verify after payment |
| **InvoiceService.CreateFromOrder** | ❌ Unknown | 0% | Conditional invoice creation |
| **Basket State Recovery** | ❌ Missing | 0% | Payment failure → Basket recovery |

---


#### REQUEST SCHEMA

```csharp
{
  "CustomerRef": 123,                  // Required: Sepidar Customer ID
  "AddressRef": 45,                    // Required: Sepidar Address ID
  "DiscountOnCustomer": 0,             // Optional: Customer-level discount
  "Price": 1000000,                    // Total before tax/discount
  "Discount": 10000,                   // Aggregate discount
  "Duty": 0,                           // Excise tax
  "Addition": 0,                       // Additional charges
  "Items": [
    {
      "ItemRef": 456,                  // Sepidar Item ID
      "Quantity": 2,                   // Quantity
      "UnitPrice": 500000,             // Unit price
      "Discount": 5000                 // Per-item discount
    }
  ]
}
```

#### RESPONSE SCHEMA

```csharp
{
  "InvoiceID": 789,                    // Sepidar-generated Invoice ID (int)
  "QuotationRef": null,                // Quotation reference
  "Number": 1001,                      // Invoice sequential number
  "Date": "2024-01-15T10:00:00Z",      // Invoice creation date
  "CustomerRef": 123,                  // Customer ID
  "CurrencyRef": 1,                    // Currency ID
  "Rate": 1.0,                         // Currency exchange rate
  "SaleTypeRef": 2,                    // Sale type
  "AddressRef": 45,                    // Address ID
  "Price": 1000000,                    // Total price
  "Tax": 90000,                        // Tax amount
  "Duty": 0,
  "Discount": 10000,
  "Addition": 0,
  "NetPrice": 1080000                  // Final price (Price + Tax - Discount)
}
```

### KEY MAPPINGS: Order → Sepidar Invoice

| Order Field | → | Sepidar Field | Notes |
|-------------|---|---|-------|
| `Order.Id` (GUID) | → | `GUID` | Business ID for tracking |
| `Order.Items[]` | → | `Items[]` | Item array (ItemRef, Qty, Price, Discount) |
| `Order.DeliveryAddress` | → | `AddressRef` | Must match Sepidar AddressRef |
| `Order.Customer` | → | `CustomerRef` | Sepidar Customer ID (cached from CustomerService) |
| `Order.SaleType` | → | `SaleTypeRef` | Sale type from config/order |
| `Order.TotalPrice` | → | `Price` | Sum of item prices before tax |
| `Order.TotalDiscount` | → | `Discount` | Aggregate discount amount |
| `Order.TotalTax` | → | `Tax` | Calculated tax (Price × TaxRate) |
| `Order.FinalPrice` | → | `NetPrice` | Final amount to pay |
| `CurrencyId` | → | `CurrencyRef` | Default currency ID |

---


```
┌─────────────────┐
│  Basket (Items) │
└────────┬────────┘
         │ Checkout(paymentMethod="CashOnDelivery", deliveryMethod="PayInStore")
         ▼
┌──────────────────────┐
│  OrderService.Create │ Status: PENDING
└────────┬─────────────┘
         │
         ├─→ Return Order (no payment needed)
         │
         ▼
┌──────────────────────────────────────┐
│  No Invoice Created                  │
│  (No online payment = No invoice)     │
└──────────────────────────────────────┘

✓ Basket: Cleared
✓ Order: PENDING (no payment to verify)
✓ Invoice: None (not applicable)
```

```
┌─────────────────┐
│  Basket (Items) │
└────────┬────────┘
         │ Checkout(paymentMethod="OnlinePayment", deliveryMethod="CodPost")
         ▼
┌──────────────────────────────────────┐
│  OrderService.Create                 │ Status: PENDING
│  - Order stored with Items           │
│  - No Invoice created yet            │
└────────┬─────────────────────────────┘
         │
         ├─→ PaymentService.Start(invoiceId=null, orderId=orderId, amount)
         │   (Create Payment with status: Created)
         │
         ▼
┌──────────────────────────┐
│  Bank Gateway (Sep)      │
│  User completes payment  │
└────────┬─────────────────┘
         │ Gateway Callback
         ▼
┌──────────────────────────┐
│  PaymentService.Callback │
│  Extract RefNum          │
└────────┬─────────────────┘
         │
         ▼
┌──────────────────────────────────────┐
│  PaymentService.Verify               │ Status: PendingVerification→Succeeded
│  1. Verify with Sep gateway          │
│  2. Update Payment.Status            │
│  3. Call OrderService.UpdateStatus   │ Status: PENDING→CONFIRMED
│     (Mark order as confirmed)        │
│  4. Call InvoiceService.CreateFromOrder
│     (CONDITIONAL: If DeliveryMethod=CodPost) │
└────────┬─────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────┐
│  InvoiceService.CreateFromOrder      │
│  1. Create Invoice entity            │
│  2. Call SepidarGateway.CreateInvoice│ InvoiceID from Sepidar
│  3. Store InvoiceID in Invoice       │
│  4. Return Invoice ID to Payment     │
└────────┬─────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────┐
│  Payment Status: Succeeded           │
│  Order Status: CONFIRMED             │
│  Invoice Status: REGISTERED (Sepidar)│
└──────────────────────────────────────┘

✓ Basket: Cleared (cannot recover)
✓ Order: CONFIRMED (with items)
✓ Invoice: REGISTERED in Sepidar
✓ Payment: VERIFIED
```

```
┌─────────────────┐
│  Basket (Items) │
└────────┬────────┘
         │ Checkout(paymentMethod="OnlinePayment", deliveryMethod="PayInStore")
         ▼
┌──────────────────────────────────────┐
│  OrderService.Create                 │ Status: PENDING
│  - Order stored with Items           │
│  - No Invoice created (PayInStore=no invoice)
└────────┬─────────────────────────────┘
         │
         ├─→ PaymentService.Start(invoiceId=null, orderId=orderId)
         │   (Create Payment with status: Created)
         │
         ▼
┌──────────────────────────┐
│  Bank Gateway (Sep)      │
│  User completes payment  │
└────────┬─────────────────┘
         │ Gateway Callback
         ▼
┌──────────────────────────────────────┐
│  PaymentService.Verify               │ Status: PendingVerification→Succeeded
│  1. Verify with Sep gateway          │
│  2. Update Payment.Status            │
│  3. Call OrderService.UpdateStatus   │ Status: PENDING→CONFIRMED
│  4. Skip InvoiceService.CreateFromOrder
│     (DeliveryMethod=PayInStore = No invoice)
└────────┬─────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────┐
│  Payment Status: Succeeded           │
│  Order Status: CONFIRMED             │
│  Invoice Status: None (N/A)          │
└──────────────────────────────────────┘

✓ Basket: Cleared
✓ Order: CONFIRMED (with items)
✓ Invoice: Not created (by design)
✓ Payment: VERIFIED (but not linked to invoice)
```

```
┌─────────────────────────────────────┐
│  Order Created: Status PENDING      │
│  Payment Created: Status Created    │
└────────┬────────────────────────────┘
         │ User at gateway (fails or cancels)
         ▼
┌──────────────────────────────────────┐
│  Gateway Callback (State=OK failed)  │
│  OR User closes browser              │
│  OR Network timeout                  │
└────────┬─────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────┐
│  PaymentService.Verify (if reached) │
│  Status: PendingVerification→Failed │
│  Do NOT call OrderService.UpdateStatus│
└────────┬─────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────┐
│  Frontend: Show error + retry option │
│  Customer: Can checkout again        │
│            (New Order will be created)
└──────────────────────────────────────┘

⚠️ PROBLEM: Old Order still in PENDING status!
⚠️ No automatic cleanup or recovery

SOLUTION NEEDED:
  Option A: Restore Basket items from Order (if Order.Items cached locally)
  Option B: Create new Order on retry (leave old one orphaned)
  Option C: Implement Order.Abandon after timeout
```

---

## ⚙️ Service Integration Points

### 1. BasketService → OrderService
**Endpoint**: `POST /v1/api/Orders/CreateFromBasket`

```csharp
// INPUT
{
  "userId": "...",              // From JWT claims
  "basketId": "...",            // From basket
  "deliveryAddressId": "...",   // Selected address
  "deliveryMethodId": 1,        // PayInStore=1, CodPost=2
  "paymentMethodId": 1          // OnlinePayment=1, CashOnDelivery=2, PayInStore=3
}

// OUTPUT
{
  "id": "guid",                 // Order ID
  "status": "PENDING",
  "items": [...],               // Order items (cart items)
  "totalPrice": 1000000
}
```

### 2. OrderService → PaymentService
**Endpoint**: `POST /v1/api/Payment`

```csharp
// INPUT
{
  "orderId": "guid",            // Order reference
  "invoiceId": null,            // Null for now (filled after invoice creation)
  "userId": "...",
  "amount": 1000000,
  "provider": 1,                // 1=Sep
  "callbackUrl": "https://domain.com/checkout/callback"
}

// OUTPUT
{
  "paymentId": "guid",
  "redirectUrl": "https://sep.shaparak.ir/...",  // Redirect user here
  "status": "Created"
}
```

### 3. PaymentService → OrderService (Verify)
**Internal Call**: `POST /v1/api/Orders/{orderId}/UpdateStatus`

```csharp
// INPUT
{
  "status": "CONFIRMED"  // After payment success
}

// OUTPUT: 200 OK
```

### 4. PaymentService → InvoiceService (Conditional)
**Endpoint**: `POST /v1/api/Invoices/CreateFromOrder`

**Condition**: Only if `Order.DeliveryMethod == CodPost`

```csharp
// INPUT
{
  "orderId": "guid",
  "customerId": "guid",          // From Order
  "sepidarCustomerId": 123,      // Resolved from CustomerService cache
  "items": [...],                // From Order.Items
  "amount": 1000000,
  "currency": 1,                 // Default currency
  "saleType": 2                  // Default sale type
}

// OUTPUT
{
  "id": "guid",                  // InvoiceService ID
  "sepidarInvoiceId": 789,       // Sepidar-assigned ID
  "sepidarInvoiceNumber": 1001,
  "status": "REGISTERED"
}
```

### 5. InvoiceService → SepidarGateway
**Endpoint**: `POST /v1/api/Invoices/`

```csharp
// INPUT (Mapped from Order)
{
  "GUID": "{Order.Id}",                    // Business ID
  "CurrencyRef": 1,                        // Default from config
  "CustomerRef": 123,                      // Sepidar Customer ID
  "AddressRef": 45,                        // Sepidar Address ID
  "SaleTypeRef": 2,                        // Default sale type
  "DiscountOnCustomer": 0,
  "Price": 1000000,                        // Order.TotalBeforeTax
  "Discount": 0,                           // Order.Discount
  "Tax": 90000,                            // Order.Tax
  "Duty": 0,
  "Addition": 0,
  "Items": [                               // From Order.Items
    {
      "ItemRef": 456,                      // Catalog item Sepidar ID
      "Quantity": 2,
      "UnitPrice": 500000,
      "Discount": 0
    }
  ]
}

// OUTPUT
{
  "InvoiceID": 789,                        // Store this!
  "Number": 1001,
  "Date": "2024-01-15T10:00:00Z",
  "NetPrice": 1090000
}
```

---

## 🚨 Critical Implementation Gaps

### Gap 1: VerifyPaymentCommandHandler Missing Orchestration
**File**: `PaymentService/Application/Features/Payments/Commands/Verify/VerifyPaymentCommandHandler.cs`

**Current State**:
```csharp
public async Task<Unit> Handle(VerifyPaymentCommand request, CancellationToken cancellationToken)
{
    // 1. ✅ Retrieve payment
    // 2. ✅ Check if already verified
    // 3. ✅ Call gateway.VerifyAsync()
    // 4. ✅ Update Payment.Status
    // ❌ MISSING: Update Order status
    // ❌ MISSING: Create Invoice (conditional)
}
```

**What's Missing**:
1. No call to `OrderService.UpdateStatus(orderId, "CONFIRMED")`
2. No check for `Order.DeliveryMethod` to determine invoice creation
3. No call to `InvoiceService.CreateFromOrder(orderId)` (conditional)
4. No error handling for downstream failures

**Required Changes**:
```csharp
public async Task<Unit> Handle(VerifyPaymentCommand request, CancellationToken cancellationToken)
{
    var payment = await _paymentRepository.GetByIdAsync(request.PaymentId);
    
    if (payment.Status == PaymentStatus.Succeeded)
        return Unit.Value;  // Already verified
    
    var verifyResult = await _gateway.VerifyAsync(payment, request.ReferenceNumber);
    
    payment.Status = verifyResult.IsSuccess ? PaymentStatus.Succeeded : PaymentStatus.Failed;
    await _paymentRepository.UpdateAsync(payment);
    
    // ✅ NEW: Update Order status if payment succeeded
    if (payment.Status == PaymentStatus.Succeeded && payment.OrderId.HasValue)
    {
        var updateOrderResult = await _orderService.UpdateStatusAsync(
            payment.OrderId.Value, 
            OrderStatus.Confirmed
        );
        
        // ✅ NEW: Create Invoice conditionally
        if (updateOrderResult.DeliveryMethod == DeliveryMethod.CodPost)
        {
            var createInvoiceResult = await _invoiceService.CreateFromOrderAsync(
                payment.OrderId.Value
            );
            payment.InvoiceId = createInvoiceResult.InvoiceId;
        }
    }
    
    return Unit.Value;
}
```

---


1. **Verify OrderService API Contract**
   - Does `OrderService.CreateFromBasket()` exist?
   - What fields does it accept/return?
   - Is status model compatible?

2. **Verify InvoiceService API Contract**
   - Does `InvoiceService.CreateFromOrder()` exist?
   - Does it call SepidarGateway internally?
   - What's the error handling model?

3. **Define Basket State Recovery**
   - Store OrderId in Basket cache?
   - Or recover from Order.Items on payment failure?
   - TTL for orphaned orders?

4. **Implement VerifyPaymentCommand Changes**
   - Add HttpClient for downstream service calls
   - Add error handling and retry logic
   - Add idempotency checks

5. **Test Complete Flow**
   - Unit tests for each scenario
   - Integration test with all services
   - Callback simulation with Sep gateway stub

---

## 🔐 Security & Error Handling

### Payment Verification Idempotency
```
┌─────────────────────────────────────────────┐
│ Gateway sends callback multiple times       │
│ (network retry, duplicate requests)         │
└────────┬────────────────────────────────────┘
         │
         ▼
┌─────────────────────────────────────────────┐
│ PaymentService.Callback:                    │
│ 1. Extract paymentId from ResNum            │
│ 2. Check if payment.Status != Created?      │
│    → Return existing result (idempotent)    │
│ 3. Only first callback triggers Verify      │
└─────────────────────────────────────────────┘

✓ OrderService.UpdateStatus only called once
✓ InvoiceService.CreateFromOrder only called once
```

### Distributed Transaction Failures
```
Scenario: Payment succeeds, Order update fails

┌──────────────────────────┐
│ Payment: SUCCEEDED       │ ✅
└──────────────────────────┘
         │
         ├→ OrderService.UpdateStatus → ❌ Timeout/500 Error
         │
         ▼
┌──────────────────────────────────────┐
│ Inconsistent State:                  │
│ - Payment says: Succeeded            │
│ - Order says: PENDING (never updated)│
│ - Customer: Confused                 │
└──────────────────────────────────────┘

Solution Options:
A) Synchronous with retry logic (Polly)
B) Event-driven (RabbitMQ): PaymentSucceeded → OrderService consumes
C) Saga pattern: Orchestrate across services with compensating trans
D) Manual reconciliation job: Detect inconsistencies and fix
```

---

Agent: AI Assistant (GitHub Copilot)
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
