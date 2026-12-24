[فارسی](./COUPLING_ANALYSIS.fa.md)

# Cross-Service Coupling Analysis

## Purpose
Analyze critical and medium cross-service coupling issues that increase architectural risk.

## Scope
- Coupling violations across core services
- Impact and risk-focused analysis
- Links to concrete implementation locations

## Prerequisites
- Familiarity with OnlineShop service boundaries
- Access to referenced service source code

## Configuration
- Analysis references code at current repository paths.
- This document is paired with [COUPLING_ANALYSIS.fa.md](./COUPLING_ANALYSIS.fa.md).

## Run / Usage
- Review critical issues first and map each item to refactoring backlog.
- Use together with [COUPLING_SOLUTIONS_COMPARISON.md](./COUPLING_SOLUTIONS_COMPARISON.md).

## Validation / Verification
- Verify each referenced path still exists after refactors.
- Confirm risk items are reflected in architecture/spec changes.

## Troubleshooting
- If a link is broken, update to the latest repository path.
- If issue severity changes, update this analysis and related specs together.

## Change Log
- 2026-04-12: Added standard documentation sections for governance compliance.

## Ownership
- Platform Engineering

**Date:** 2026-03-29  
**Status:** Draft  
**Focus:** Coupling violations only

---

## 🔴 Critical Coupling Issues (5)

### 1. PaymentService → OrderService (WRITE)

**Location:** [corevia-payment: PaymentService.Application/.../VerifyPaymentCommandHandler.cs](https://gitlab.example.invalid/corevia/payment/-/blob/develop/PaymentService.Application/Features/Payments/Commands/Verify/VerifyPaymentCommandHandler.cs)

**Type:** Service orchestration (WRITE operation)

**Problem:**
```csharp
// Line 142
await _orderService.UpdateOrderStatusAsync(orderId, 3 /* Confirmed */);

// Line 145
var order = await _orderService.GetOrderByIdAsync(orderId);
```

**Analysis:**
- PaymentService directly updates Order status
- PaymentService should only manage Payment lifecycle
- OrderService should own Order state transitions
- **Tight coupling:** PaymentService knows about Order status values (3 = Confirmed, 4 = Failed)

**Impact:**
- If OrderService changes status enum → PaymentService breaks
- PaymentService responsible for Order orchestration (not its domain)
- Hard to test independently

---

### 2. PaymentService → InvoiceService (WRITE)

**Location:** [corevia-payment: PaymentService.Application/.../VerifyPaymentCommandHandler.cs](https://gitlab.example.invalid/corevia/payment/-/blob/develop/PaymentService.Application/Features/Payments/Commands/Verify/VerifyPaymentCommandHandler.cs)

**Type:** Service orchestration (WRITE operation)

**Problem:**
```csharp
// Line 161
var invoiceIdRaw = await _invoiceService.CreateInvoiceBasedOnQuotationAsync(orderId);
```

**Analysis:**
- PaymentService creates Invoice
- InvoiceService should own Invoice creation logic
- PaymentService should only care about Payment verification
- **Circular responsibility:** Payment creates Invoice, but Invoice belongs to Order domain

**Impact:**
- InvoiceService logic triggered from PaymentService
- If Invoice creation fails → Payment is already committed (data corruption)
- PaymentService too complex

---

### 3. BasketService → OrderService (WRITE)

**Location:** [BasketService/BasketService.Application/Features/Baskets/Commands/Checkout/CheckoutBasketCommandHandler.cs](../BasketService/BasketService.Application/Features/Baskets/Commands/Checkout/CheckoutBasketCommandHandler.cs)

**Type:** Direct service call (WRITE operation)

**Problem:**
```csharp
var orderResult = await _orderService.CreateOrderAsync(payload);
```

**Analysis:**
- BasketService orchestrates Order creation
- BasketService should only manage Basket lifecycle
- OrderService should own Order creation
- **Responsibility violation:** Checkout logic should trigger Order creation, not directly call it

**Impact:**
- If OrderService fails → Basket stuck (transaction not atomic)
- BasketService knows Order creation details
- Orphaned baskets if Order creation partially fails

---

### 4. BasketService → PaymentService (WRITE)

**Location:** [BasketService/BasketService.Application/Features/Baskets/Commands/Checkout/CheckoutBasketCommandHandler.cs](../BasketService/BasketService.Application/Features/Baskets/Commands/Checkout/CheckoutBasketCommandHandler.cs)

**Type:** Direct service call (WRITE operation)

**Problem:**
```csharp
var paymentResult = await _paymentService.StartPaymentAsync(...);
```

**Analysis:**
- BasketService orchestrates Payment start
- Checkout should trigger Order + Payment creation sequentially
- Both should be independent of each other
- **Ordering issue:** What if Order succeeds but Payment fails?

**Impact:**
- Orphaned orders without payments
- Orphaned payments without orders
- Data inconsistency

---

### 5. IdentityService → OTPService (WRITE)

**Location:** [IdentityService/IdentityService.Application/Features/Identity/Commands/Send/SendCommandHandler.cs](../IdentityService/IdentityService.Application/Features/Identity/Commands/Send/SendCommandHandler.cs#L9)

**Type:** Synchronous service call

**Problem:**
```csharp
await _otpClient.SendCodeAsync(request.Request.PhoneNumber, cancellationToken);
```

**Analysis:**
- IdentityService synchronously calls OTPService
- Login flow blocks until OTP is sent
- If OTPService is slow → User blocked
- **Synchronous dependency:** Should be async

**Impact:**
- Cascading timeouts (OTPService down → IdentityService down → Gateway down)
- User cannot proceed if OCS is delayed
- Not resilient

---

## 🟡 Medium Coupling Issues (3)

### 6. InvoiceService → OrderService (READ)

**Location:** [InvoiceService/InvoiceService.Infrastructure/ServiceClients/OrderServiceClient.cs](../InvoiceService/InvoiceService.Infrastructure/ServiceClients/OrderServiceClient.cs)

**Type:** Information dependency (READ operation)

**Problem:**
```csharp
var order = await _orderServiceClient.GetOrderByIdAsync(orderId);
```

**Analysis:**
- InvoiceService depends on OrderService for Order data
- When creating invoice: needs order details
- **Acceptable but creates coupling:** Invoice correctness depends on Order state

**Impact:**
- If OrderService changes Order contract → InvoiceService may break
- Tight coupling for read-only operations
- Less severe than WRITE coupling

---

### 7. InvoiceService → CatalogService (READ)

**Location:** [InvoiceService/InvoiceService.Infrastructure/ServiceClients/CatalogServiceClient.cs](../InvoiceService/InvoiceService.Infrastructure/ServiceClients/CatalogServiceClient.cs)

**Type:** Information dependency (READ operation)

**Problem:**
```csharp
var prices = await _catalogServiceClient.GetCurrentPricesAsync(itemIds);
```

**Analysis:**
- InvoiceService fetches current prices from CatalogService
- Prices used in invoice calculations
- **Data freshness issue:** Prices can change after invoice created

**Impact:**
- Invoice has real-time data (not snapshot)
- Accounting discrepancy if prices change later
- No historical price record

---

### 8. BasketService → CatalogService (READ)

**Location:** [BasketService/BasketService.Infrastructure/ExternalServices/CatalogServiceClient.cs](../BasketService/BasketService.Infrastructure/ExternalServices/CatalogServiceClient.cs)

**Type:** Information dependency (READ operation)

**Problem:**
```csharp
var prices = await _catalogService.GetCurrentPriceAsync(...);
```

**Analysis:**
- BasketService validates prices from CatalogService
- Ensures pricing is current during checkout
- **Acceptable for basket operations**

**Impact:**
- If CatalogService slow → Checkout slow
- Less critical than WRITE coupling
- Still a dependency

---

## 📊 Coupling Matrix

| Source | Target | Operation | Type | Severity | Domain Violation |
|--------|--------|-----------|------|----------|------------------|
| **PaymentService** | OrderService | UpdateStatus | WRITE | 🔴 CRITICAL | Payment shouldn't manage Order state |
| **PaymentService** | InvoiceService | CreateInvoice | WRITE | 🔴 CRITICAL | Payment shouldn't create Invoice |
| **BasketService** | OrderService | CreateOrder | WRITE | 🔴 CRITICAL | Basket shouldn't orchestrate Order creation |
| **BasketService** | PaymentService | StartPayment | WRITE | 🔴 CRITICAL | Basket shouldn't orchestrate Payment creation |
| **IdentityService** | OTPService | SendCode | WRITE | 🔴 CRITICAL | Sync call blocks login |
| **InvoiceService** | OrderService | GetOrder | READ | 🟡 MEDIUM | Acceptable read, but creates dependency |
| **InvoiceService** | CatalogService | GetPrices | READ | 🟡 MEDIUM | Stale data risk |
| **BasketService** | CatalogService | GetPrice | READ | 🟡 MEDIUM | Acceptable for validation |

---

## 🎯 Solution: Decouple Using Events

### Current State (Coupled):
```
BasketService
  └─ Sync call: OrderService.CreateOrder()
  └─ Sync call: PaymentService.StartPayment()
     ↓
OrderService
  ├─ Now owns Order (but created by BasketService)
  └─ Waits for Payment

PaymentService
  └─ Sync call: OrderService.UpdateStatus()
  └─ Sync call: InvoiceService.CreateInvoice()
     ↓
InvoiceService
  ├─ Created by PaymentService (not owned)
  └─ Read current prices (stale risk)
```

### Target State (Event-Driven):
```
BasketService (publishes)
  └─ Event: BasketCheckedOut { basket, items, snapshot }

OrderService (subscribes)
  └─ Creates Order from event
  └─ Publishes: OrderCreated { orderId, ... }

PaymentService (subscribes to BasketCheckedOut)
  └─ Starts Payment
  └─ Publishes: PaymentSucceeded or PaymentFailed

Saga/Orchestrator (subscribes)
  ├─ Waits: OrderCreated + PaymentSucceeded
  ├─ Updates Order status (via OrderService API)
  └─ Triggers InvoiceService.CreateInvoice()

InvoiceService (subscribes to OrderCreated or triggered by Saga)
  └─ Creates Invoice with OrderSnapshot (not live data)
```

---

## ✅ Decoupling Checklist

- [ ] PaymentService: Remove OrderServiceClient.UpdateOrderStatusAsync()
  - [ ] Publish PaymentSucceeded event instead
  - [ ] Let OrderService subscribe and update status
  
- [ ] PaymentService: Remove InvoiceServiceClient
  - [ ] Publish PaymentSucceeded event with snapshots
  - [ ] Saga orchestrator calls InvoiceService
  
- [ ] BasketService: Remove direct OrderService.CreateOrderAsync()
  - [ ] Publish CheckoutRequested event
  - [ ] OrderService subscribes and creates Order
  
- [ ] BasketService: Remove direct PaymentService.StartPaymentAsync()
  - [ ] OrderService creates → publishes OrderCreated
  - [ ] PaymentService subscribes to order events
  
- [ ] IdentityService: Move OTP send to async handler
  - [ ] Publish SendOtpRequested event
  - [ ] OTPService subscribes and sends async

- [ ] InvoiceService: Use Order snapshot, not live query
  - [ ] Accept OrderSnapshot from event payload
  - [ ] Cache CatalogService prices at invoice time
  
---

## 📋 Acceptance Criteria

After refactoring:

- [ ] No cross-service WRITE calls (only READ for queries)
- [ ] All async operations use event bus
- [ ] No orchestration in handlers (only domain logic)
- [ ] Each service owns its domain only
- [ ] Services can start/stop independently
- [ ] No hard-coded status values (use configuration or events)
- [ ] Data snapshots captured at event time (not live queries)
