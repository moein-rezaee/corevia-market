[فارسی](./PAYMENT_FLOW_SCENARIOS.fa.md)



---


|---|----------------|---------------|----------|-----------------|-------|

---

## 🔄 Flow Diagrams


```
┌─────────────────┐
│  Basket (Items) │
└────────┬────────┘
         │ Checkout(
         │   deliveryMethod=PayInStore,
         │   paymentMethod=PayInStore
         │ )
         ▼
┌──────────────────────┐
│  OrderService.Create │ 
│  Status: Pending     │
│  DeliveryMethod: PayInStore
│  PaymentMethod: PayInStore
└────────┬─────────────┘
         │
         │
         ▼
┌──────────────────────────────────────┐
│  Order Status: Pending               │
└──────────────────────────────────────┘

✅ Basket: Cleared
✅ Order: PENDING (awaiting store pickup + payment)
✅ Invoice: Not created
✅ Payment: Manual at store
```

---


```
┌─────────────────┐
│  Basket (Items) │
└────────┬────────┘
         │ Checkout(
         │   deliveryMethod=PayInStore,
         │   paymentMethod=OnlinePayment
         │ )
         ▼
┌──────────────────────────────────────┐
│  OrderService.Create                 │ Status: PENDING
│  DeliveryMethod: PayInStore          │
│  PaymentMethod: OnlinePayment        │
└────────┬─────────────────────────────┘
         │
         ├─→ PaymentService.Start(orderId, amount)
         │
         ▼
┌──────────────────────┐
│  Bank Gateway (Sep)  │
│  User pays online    │
└────────┬─────────────┘
         │ Gateway Callback
         ▼
┌──────────────────────────────────────┐
│  PaymentService.Verify               │
│  1. Verify with Sep gateway          │
│  2. Update Payment.Status = Succeeded│
│  3. Call OrderService.UpdateStatus   │ Status: PENDING → CONFIRMED
│  4. Optional: Create Invoice         │ (for accounting)
└────────┬─────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────┐
│  Payment: SUCCEEDED                  │
│  Order: CONFIRMED                    │
│  Invoice: Optional (accounting only) │
└──────────────────────────────────────┘

✅ Basket: Cleared
✅ Order: CONFIRMED
✅ Invoice: Optional
✅ Payment: VERIFIED online
```

---


```
┌─────────────────┐
│  Basket (Items) │
└────────┬────────┘
         │ Checkout(
         │   deliveryMethod=CodPost,
         │   paymentMethod=OnlinePayment
         │ )
         ▼
┌──────────────────────────────────────┐
│  OrderService.Create                 │ Status: PENDING
│  PaymentMethod: OnlinePayment        │
└────────┬─────────────────────────────┘
         │
         ├─→ PaymentService.Start(orderId, amount)
         │
         ▼
┌──────────────────────┐
│  Bank Gateway (Sep)  │
│  User pays online    │
└────────┬─────────────┘
         │ Gateway Callback
         ▼
┌──────────────────────────────────────┐
│  PaymentService.Verify               │ Status: PendingVerification→Succeeded
│  1. Verify with Sep gateway          │
│  2. Update Payment.Status = Succeeded│
│  3. Call OrderService.UpdateStatus   │ Status: PENDING → CONFIRMED
│  4. Call InvoiceService.CreateFromOrder
│     (CodPost = YES, create invoice) │
└────────┬─────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────┐
│  InvoiceService.CreateFromOrder      │
│  1. Fetch Order details              │
│  2. Create Invoice entity            │
│  3. Call SepidarGateway.CreateInvoice│
│  4. Store InvoiceID in Invoice       │
└────────┬─────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────┐
│  Payment: SUCCEEDED                  │
│  Order: CONFIRMED                    │
│  Invoice: REGISTERED (Sepidar)       │
└──────────────────────────────────────┘

✅ Basket: Cleared
✅ Order: CONFIRMED (with items)
✅ Invoice: REGISTERED in Sepidar (required for postal)
✅ Payment: VERIFIED online
```

---


```
┌─────────────────────────────────────┐
│  Order Created: Status PENDING      │
│  Payment Created: Status Created    │
└────────┬────────────────────────────┘
         │ User at gateway (fails/cancels)
         ▼
┌──────────────────────────────────────┐
│  Gateway Callback (State != OK)      │
│  OR User closes browser              │
│  OR Network timeout                  │
└────────┬─────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────┐
│  PaymentService.Verify               │
│  Status: PendingVerification→Failed  │
│  Do NOT call OrderService.UpdateStatus│
│  Order stays PENDING                 │
└────────┬─────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────┐
│  Frontend: Show error + retry option │
│  Customer: Can retry checkout        │
└──────────────────────────────────────┘

⚠️ Order remains PENDING
⚠️ Customer can retry (same Order or new Order)
```

---

## 🔐 Business Logic Summary

### Invoice Creation Rules
```python
def should_create_invoice(order):
    if order.deliveryMethod == CodPost:
        return True
    
    if order.deliveryMethod == PayInStore and order.paymentMethod == OnlinePayment:
        return True  # Optional for accounting
    
    return False
```

### Payment Service Call Rules
```python
def should_call_payment_service(order):
    return order.paymentMethod == OnlinePayment
```

### Order Status Flow
```
Draft (initial)
  ↓
Pending (after checkout)
  ├─→ Confirmed (if payment succeeded OR PayInStore payment method)
  ├─→ PaymentFailed (if online payment failed)
  └─→ Cancelled (user cancels)
```

---

## 🚨 Invalid Combinations

### ❌ CodPost + PayInStore
```

```


---

## ✅ Implementation Checklist

- [x] DeliveryMethod enum (2 values)
- [x] PaymentMethod enum (2 values)
- [x] OrderStatus enum updated
- [x] Order entity with DeliveryMethod/PaymentMethod
- [x] OrderDto updated
- [x] UpdateOrderCommand/Handler implemented
- [x] All Map() functions updated
- [ ] Validation: Reject CodPost + PayInStore combination
- [ ] CreateOrderCommand updated
- [ ] BasketService.Checkout implementation
- [ ] PaymentService.Verify orchestration
- [ ] InvoiceService.CreateFromOrder implementation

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
