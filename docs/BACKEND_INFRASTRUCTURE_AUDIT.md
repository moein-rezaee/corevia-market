[فارسی](./BACKEND_INFRASTRUCTURE_AUDIT.fa.md)

# 🔍 Backend Infrastructure Audit - Foundation Check


---


|---------|-------|---------|

---


---


```json
{
  "GUID": "string",
  "CurrencyRef": "int",
  "CustomerRef": "int",
  "AddressRef": "int",
  "SaleTypeRef": "int",
  "DiscountOnCustomer": "number",
  "Price": "number",
  "Discount": "number",
  "Tax": "number",
  "Duty": "number",
  "Addition": "number",
  "Items": [
    {
      "ItemRef": "int",
      "Quantity": "number",
      "UnitPrice": "number",
      "Discount": "number"
    }
  ]
}
```

**Response Schema:**
```json
{
  "InvoiceID": "int",
  "OrderRef": "int (nullable)",
  "QuotationRef": "int (nullable)",
  "Number": "int",
  "Date": "datetime",
  "CustomerRef": "int",
  "CurrencyRef": "int",
  "Rate": "number",
  "SaleTypeRef": "int",
  "AddressRef": "int",
  "Price": "number",
  "Tax": "number",
  "Duty": "number",
  "Discount": "number",
  "Addition": "number",
  "NetPrice": "number"
}
```


---


---


```
POST   /v1/api/Order            → Create Order           ✅
GET    /v1/api/Order/{id}       → Get Order by ID        ✅
PUT    /v1/api/Order/{id}       → Update Order           ✅
DELETE /v1/api/Order/{id}       → Delete Order           ✅
GET    /v1/api/Order/Paged      → Get Orders (Paginated) ✅
POST   /v1/api/Order/{id}/Close → Close Order            ✅
```

```csharp
public class Order
{
    public string Id { get; set; }
    public int Number { get; set; }
    public DateTimeOffset Date { get; set; }
    public bool Closed { get; set; }
    public string CustomerId { get; set; }
    public string CurrencyId { get; set; }
    public string AddressId { get; set; }
    public string SaleTypeId { get; set; }
    public DeliveryMethod? DeliveryMethod { get; set; }  // ✅ UPDATED
    public PaymentMethod? PaymentMethod { get; set; }    // ✅ UPDATED
    public double Price { get; set; }
    public double Discount { get; set; }
    public double Tax { get; set; }
    public OrderStatus Status { get; set; }              // ✅ UPDATED ENUM
    // ... OrderItems
}
```

### ✅ CreateOrderCommand
```csharp
public sealed class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, OrderDto>
{
    public async Task<OrderDto> Handle(CreateOrderCommand request, CancellationToken ct)
    {
        var order = await _provider.CreateAsync(...);
        return Map(order);
    }
}
```


---


```
POST   /v1/api/Invoice              → Create Invoice           ✅
POST   /v1/api/Invoice/BasedOnOrder → Create from Order        ⚠️ 501 NOT IMPLEMENTED
POST   /v1/api/Invoice/BasedOnQuotation → Create from Quotation ✅
GET    /v1/api/Invoice/{id}         → Get Invoice by ID        ✅
GET    /v1/api/Invoice/Paged        → Get Invoices (Paginated) ✅
```

```csharp
public class Invoice
{
    public string Id { get; set; }
    public string Number { get; set; }
    public DateTimeOffset Date { get; set; }
    public string CustomerId { get; set; }
    public string CurrencyId { get; set; }
    public string AddressId { get; set; }
    public string SaleTypeId { get; set; }
    public double Price { get; set; }
    public double Discount { get; set; }
    public double Tax { get; set; }
    // ... InvoiceItems
}
```

### ❌ CreateInvoiceBasedOnOrderCommandHandler
```csharp
public sealed class CreateInvoiceBasedOnOrderCommandHandler 
    : IRequestHandler<CreateInvoiceBasedOnOrderCommand, InvoiceDto>
{
    public Task<InvoiceDto> Handle(CreateInvoiceBasedOnOrderCommand request, CancellationToken ct)
    {
        // ❌ FAIL - NOT IMPLEMENTED
        throw new NotImplementedFeatureException(
            "Creating invoices based on orders is not implemented yet.");
    }
}
```

### ✅ CreateInvoiceCommandHandler
```csharp
public sealed class CreateInvoiceCommandHandler 
    : IRequestHandler<CreateInvoiceCommand, InvoiceDto>
{
    public async Task<InvoiceDto> Handle(CreateInvoiceCommand request, CancellationToken ct)
    {
        var created = await _repository.CreateAsync(draft, ct);
        return MapToDto(created);
    }
}
```


---


### 🔴 Critical Issues

|-------|-------|--------|

---


---


---

## 🔧 Implementation Roadmap

```
```

```
❌ Order entity → Sepidar Invoice DTO mapping
❌ Exception handling + logging
```

```
❌ Conditional logic: CodPost → create invoice, PayInStore → skip
```

```
❌ Sepidar Invoice API response validation
```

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
