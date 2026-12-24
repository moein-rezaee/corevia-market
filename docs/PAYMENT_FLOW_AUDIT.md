[فارسی](./PAYMENT_FLOW_AUDIT.fa.md)

# 🔍 Payment Flow Implementation Audit Report


**Date**: December 13, 2025
**Status**: ✅ COMPLETE & READY

---


### 1️⃣ **BasketService** 

- ✅ Orchestration: Basket → Order → Payment


**Current Version**: 1.0.5
**New Version**: 1.0.6 ✨

---

### 2️⃣ **PaymentService**

- ✅ POST /v1/api/Payment/Callback/Sep - Callback


**Current Version**: 1.0.4
**New Version**: 1.0.5 ✨

---

### 3️⃣ **OrderService**


**Current Version**: 1.0.13
**New Version**: 1.0.14 ✨

---

### 4️⃣ **InvoiceService**


**Current Version**: 1.0.12
**New Version**: 1.0.13 ✨

---

### 5️⃣ **IdentityService**


**Current Version**: 1.0.6
**New Version**: 1.0.7 ✨

---

### 6️⃣ **SepidarGateway**


**Current Version**: 1.0.17
**New Version**: 1.0.18 ✨

---

### 7️⃣ **Frontend (nik-plus)**

- ✅ `useCart.ts` - `checkout()` param: returnUrl → callbackUrl
- ✅ `server/api/basket/checkout.post.ts` - callbackUrl forward
- ✅ `pages/checkout/callback.vue` - Type-safe response handling

**Version**: N/A (Frontend)

---

## 🗄️ Database Migration Status

|--------|---------------|--------------------|-------|


---

## 🔄 Seed Data Status

### IdentityService Seed Changes ✅
```csharp
// basket-service M2M Client
new AuthClient
{
    ClientId = "basket-service",
    AllowedScopes = ["catalog.validate", "customer.read"]
}

// payment-service M2M Client
new AuthClient
{
    ClientId = "payment-service",
    AllowedScopes = ["invoices.create", "invoices.read", "orders.status"]
}

new Scope { Name = "sepidar.orders.read/write" }
new Scope { Name = "sepidar.invoices.read/write" }
new Scope { Name = "catalog.validate" }
new Scope { Name = "orders.status" }
new Scope { Name = "invoices.create/read" }
```


---

## 🚀 Deployment Checklist

### Before Deploy:


### Version Update Process:

```bash
```

---

## 🔐 Security Check

- ✅ M2M Token validation
- ✅ Scope isolation enforced
- ✅ CallbackUrl validation (HTTPS required in production)
- ✅ Sep gateway security (terminal ID/password in .env only)
- ✅ No secrets in code

---

## 📋 Endpoint Changes Summary

| Service | Method | Path | Change | Version |
|---------|--------|------|--------|---------|
| BasketService | POST | /v1/api/Me/Basket/Checkout | ✨ callbackUrl | 1.0.6 |

---

## ✅ Status Summary

```
🔴 → 🟡 → 🟢

Backend:  🟢 100% Complete
Frontend: 🟢 100% Complete
Database: 🟡 IdentityService only (seed)
Testing:  🟡 E2E tests needed

Ready for: ✅ Staging Deploy
```

---

## 📝 Next Steps

1. ✅ **Commit Changes**
   ```bash
   git add .
   git commit -m "feat: Complete payment flow with scope isolation

   - BasketService: checkout with callbackUrl
   - OrderService: PUT /Status endpoint
   - InvoiceService: POST /Invoice endpoint
   - PaymentService: Sep gateway integration
   - IdentityService: M2M client seeding
   - Frontend: payment verify endpoint + callback handling"
   ```

2. ✅ **Update Version Files**
   ```bash
   - BasketService/.env: 1.0.5 → 1.0.6
   - OrderService/.env: 1.0.13 → 1.0.14
   - InvoiceService/.env: 1.0.12 → 1.0.13
   - PaymentService/.env: 1.0.4 → 1.0.5
   - IdentityService/.env: 1.0.6 → 1.0.7
   - SepidarGateway/.env: 1.0.17 → 1.0.18
   ```

3. ✅ **Run IdentityService**
   ```bash
   cd IdentityService
   docker-compose up
   ```

4. ✅ **Test Payment Flow**
   ```bash
   cd ../corevia-nikplus-ui
   npm run dev
   # Add item → Checkout → Pay → Callback
   ```

5. ✅ **Deploy**
   ```bash
   docker-compose build
   docker-compose up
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
