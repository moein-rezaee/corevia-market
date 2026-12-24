[فارسی](./ORDER_API_CONTRACTS.fa.md)

# 📋 Order Service API Contracts


## Order Entities & Enums

### DeliveryMethod
```csharp
public enum DeliveryMethod
{
}
```

### PaymentMethod
```csharp
public enum PaymentMethod
{
}
```

### OrderStatus
```csharp
public enum OrderStatus
{
}
```

---

## API Endpoints

### Create Order

**POST** `/v1/api/Orders`

**Authentication**: Required (Bearer Token)

#### Request

```json
{
  "basketId": "550e8400-e29b-41d4-a716-446655440000",
  "addressId": "550e8400-e29b-41d4-a716-446655440001",
  "deliveryMethod": 2,
  "paymentMethod": 1,
  "returnUrl": "https://nikplus.local/checkout/callback"
}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `basketId` | GUID | ❌ | Customer's basket ID (optional; enables idempotent create) |
| `addressId` | GUID | ✅ | Delivery address from CustomerService |
| `deliveryMethod` | enum | ✅ | `1=PayInStore`, `2=CodPost` |
| `paymentMethod` | enum | ✅ | `1=OnlinePayment`, `2=PayInStore` |
| `returnUrl` | string | ✅ | Callback URL for payment (e.g., `/checkout/callback`) |

#### Response

**Status**: `201 Created`

```json
{
  "id": "550e8400-e29b-41d4-a716-446655440002",
  "number": 1001,
  "date": "2025-01-13T10:30:00Z",
  "closed": false,
  "currencyId": "1",
  "customerId": "550e8400-e29b-41d4-a716-446655440003",
  "addressId": "550e8400-e29b-41d4-a716-446655440001",
  "saleTypeId": "2",
  "deliveryMethod": 2,
  "paymentMethod": 1,
  "discountOnCustomer": 0,
  "price": 1000000,
  "discount": 10000,
  "tax": 90000,
  "duty": 0,
  "addition": 0,
  "netPrice": 1080000,
  "description": null,
  "expirationDate": null,
  "items": [
    {
      "id": "550e8400-e29b-41d4-a716-446655440004",
      "itemId": "550e8400-e29b-41d4-a716-446655440005",
      "itemTitle": "iPhone 15 Pro",
      "tracingId": null,
      "stockId": null,
      "quantity": 2,
      "secondaryQuantity": null,
      "fee": 500000,
      "price": 1000000,
      "discount": 0,
      "tax": 90000,
      "duty": 0,
      "addition": 0,
      "netPrice": 1080000
    }
  ]
}
```

---

### Update Order Status

**PUT** `/v1/api/Orders/{id}`

**Authentication**: Required (Bearer Token - admin/PaymentService internal only)

#### Request

```json
{
  "status": 3
}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `status` | enum | ✅ | New status: `2=Pending`, `3=Confirmed`, `4=PaymentFailed`, `5=Cancelled` |
| `deliveryMethod` | enum | ❌ | Update delivery method |
| `paymentMethod` | enum | ❌ | Update payment method |
| `addressId` | GUID | ❌ | Change delivery address |
| `totalAmount` | decimal | ❌ | Update total (for refunds, etc.) |

#### Response

**Status**: `200 OK`

```json
{
  "id": "550e8400-e29b-41d4-a716-446655440002",
  "status": 3,
  ... (same as Create response)
}
```

---

### Get Order by ID

**GET** `/v1/api/Orders/{id}`

**Authentication**: Required (Bearer Token)

#### Response

**Status**: `200 OK` (same schema as Create response)

---

### Get Orders (Paged)

**GET** `/v1/api/Orders?pageNumber=1&pageSize=10`

**Authentication**: Required (Bearer Token)

#### Response

**Status**: `200 OK`

```json
{
  "pageNumber": 1,
  "pageSize": 10,
  "totalItems": 25,
  "totalPages": 3,
  "items": [
    {
      "id": "550e8400-e29b-41d4-a716-446655440002",
      ... (full order object)
    }
  ]
}
```

---

### Get User's Orders

**GET** `/v1/api/Me/Orders?pageNumber=1&pageSize=10`

**Authentication**: Required (Bearer Token - extracts UserId from JWT claims)

#### Response

**Status**: `200 OK`

Same pagination structure as above, filtered by current user.

---

## Business Rules & Validations

### Order Creation Rules

1. **Basket Validation**
   - Basket must have at least 1 item
   - All items must have valid quantities
   - Price and stock validation against CatalogService
   - `basketId` is optional; if omitted, order is created without basket linkage and no idempotent dedup is applied

2. **Address Validation**
   - Address must belong to user
   - Address must be valid (from CustomerService)

3. **DeliveryMethod Rules**
   - `PayInStore`: Customer collects at store

4. **PaymentMethod Rules by Delivery**
   - If `DeliveryMethod=PayInStore`:
     - Allowed: `OnlinePayment`, `PayInStore`
   - If `DeliveryMethod=CodPost`:
     - Allowed: `OnlinePayment` only

5. **Combination Validation**
   ```
   ❌ INVALID: DeliveryMethod=CodPost + PaymentMethod=PayInStore
   ```

6. **Invoice Creation Logic**
   ```csharp
   bool ShouldCreateInvoice(Order order)
   {
       if (order.DeliveryMethod == DeliveryMethod.CodPost)
           return true;
       
       if (order.DeliveryMethod == DeliveryMethod.PayInStore 
           && order.PaymentMethod == PaymentMethod.OnlinePayment)
           return true; // Optional
       
       return false;
   }
   ```

7. **Payment Service Integration**
   ```csharp
   bool ShouldCallPaymentService(Order order)
   {
       return order.PaymentMethod == PaymentMethod.OnlinePayment;
   }
   ```

### Valid Combinations Table

|----------------|---------------|----------|-----------------|-------|

### Order Status Transitions

```
Draft (initial state from basket)
  ↓
Pending (after checkout)
  ├─→ Confirmed (payment approved OR non-online payment)
  ├─→ PaymentFailed (online payment failed)
  └─→ Cancelled (user cancels)

Confirmed
  └─→ (shipped, delivered - managed by fulfillment system)
```

---

## Implementation Checklist

- [x] `DeliveryMethod` enum created
- [x] `PaymentMethod` enum created
- [x] `OrderStatus` enum updated
- [x] `Order` entity updated with DeliveryMethod/PaymentMethod
- [x] `OrderDto` updated with new fields
- [x] `UpdateOrderCommand` updated
- [x] `UpdateOrderCommandHandler` implemented
- [x] All `Map()` functions updated across handlers
- [ ] `CreateOrderCommand` updated to accept DeliveryMethod/PaymentMethod
- [ ] `CreateOrderCommandHandler` updated to store them
- [ ] Request/Response contracts (API) created
- [ ] Validators for rules above
- [ ] Integration tests
- [ ] Documentation (README)

---

## Integration Points

### From BasketService
```
POST /v1/api/Orders
{
  "basketId": ...,
  "addressId": ...,
  "deliveryMethod": ...,
  "paymentMethod": ...,
  "returnUrl": ...
}
```

### From PaymentService
```
PUT /v1/api/Orders/{orderId}
{
  "status": 3  // Confirmed
}
```

### From InvoiceService
```
GET /v1/api/Orders/{orderId}
(fetch full order details for invoice mapping)
```

---

## Entity Relationships

```
Order (OrderService)
├─ Items[] (OrderItem)
├─ UserId → User (IdentityService)
├─ CustomerId → Customer (CustomerService)
├─ AddressId → Address (CustomerService)
├─ CurrencyId → Currency (Reference data)
├─ SaleTypeId → SaleType (Reference data)
├─ DeliveryMethod ← derived from enum
└─ PaymentMethod ← derived from enum

↓ (after online payment)

Payment (PaymentService)
├─ OrderId → Order (OrderService)
├─ InvoiceId → Invoice (InvoiceService)
└─ Status tracks payment lifecycle

↓ (if CodPost)

Invoice (InvoiceService)
├─ OrderId → Order (OrderService)
├─ SepidarInvoiceId → Sepidar Invoice
└─ Items[] (from Order.Items)
```
