[فارسی](./PAYMENT_FLOW_SUMMARY.fa.md)

# 🎯 Payment Flow Implementation - Complete Audit Summary


---


|-------|--------|------|-----|
| **BasketService** | Checkout with callbackUrl | 1.0.5 → **1.0.6** ✨ | Payment Flow |
| **OrderService** | PUT /Status endpoint | 1.0.13 → **1.0.14** ✨ | Payment Flow |
| **InvoiceService** | POST /Invoice endpoint | 1.0.12 → **1.0.13** ✨ | Payment Flow |
| **PaymentService** | Sep gateway complete | 1.0.4 → **1.0.5** ✨ | Payment Flow |
| **IdentityService** | M2M client seeding | 1.0.6 → **1.0.7** ✨ | Auth |
| **SepidarGateway** | AllowedScopes config | 1.0.17 → **1.0.18** ✨ | Security |


- **nik-plus**: checkout endpoint + payment verify + callback handling ✨

---


```
Step 1: Add Product
  └─ Frontend: /products → Add to Cart
     Backend: BasketService.AddItem()

Step 2: Select Delivery & Payment
  └─ Frontend: /cart → Set Address/DeliveryMethod/PaymentMethod
     Backend: BasketService.SetAddress/Delivery/Payment

Step 3: Checkout ✨ MODIFIED
  └─ Frontend: /checkout → Click Checkout
     Backend: BasketService.Checkout(callbackUrl)
              ├─ CatalogService.CheckoutValidate()
              ├─ OrderService.CreateOrder()
              └─ PaymentService.StartPayment(callbackUrl)
     Result: redirectUrl to Sep gateway

Step 4: Payment at Bank
  └─ Frontend: Redirect to Sep gateway
     User: Complete payment
     Bank: POST /Payment/Callback/Sep

Step 5: Verify Payment ✨ NEW
  └─ Backend: PaymentService.Verify()
              ├─ Query Sep for transaction
              ├─ Update Payment status
              └─ Sync with Invoice
     Frontend: POST /api/payment/verify

Step 6: Success Page
  └─ Frontend: /checkout/callback
     Display: Order ID + Transaction Ref + Amount
```

---

## 🗄️ Database Changes

### **Migration Required?**

### **What to Do:**
```bash
# 1. Run IdentityService
cd IdentityService
docker-compose up

# 2. Verify Seeding
curl http://localhost:5270/health

# 3. Check M2M clients in database
# SELECT * FROM AuthClients WHERE ClientId LIKE 'basket%' OR ClientId LIKE 'payment%'
```

### **No Data Loss:**

---

## 🔐 Security Checklist

| Item | Status | Notes |
|------|--------|-------|
| **M2M Auth** | ✅ | ServiceAuthExtension with token cache |
| **Scope Isolation** | ✅ | Each service has own scope set |
| **SepidarGateway Protection** | ✅ | AllowedScopes on all routes |
| **CallbackUrl Validation** | ✅ | HTTPS required in production |
| **Sep Terminal Credentials** | ✅ | .env only (never in code) |
| **No Secrets in Logs** | ✅ | Masked logging for sensitive data |
| **HTTPS Ready** | ✅ | Conditional UseHttpsRedirection() |

---

## 📋 Deployment Steps

### **Pre-Deployment:**
```bash
# 1. Build all services
dotnet build Corevia.sln

# 2. Build Docker images
docker-compose build --no-cache

# 3. Run database migrations
cd IdentityService && docker-compose up
# Wait for seed to complete
sleep 5 && docker-compose down

# 4. Test locally
docker-compose up -d
npm run dev  # Frontend on :3000
```

### **Health Checks:**
```bash
# BasketService
curl http://localhost:5269/ 
# Expected: {name: "BasketService", version: "1.0.6"}

# OrderService
curl http://localhost:5271/
# Expected: {name: "OrderService", version: "1.0.14"}

# PaymentService
curl http://localhost:5273/
# Expected: {name: "PaymentService", version: "1.0.5"}

# IdentityService
curl http://localhost:5270/health
# Expected: {"status": "Healthy"}
```

### **Test Payment Flow:**
```bash
# 1. Login
cd ../corevia-nikplus-ui
curl -X POST http://localhost:5270/api/Identity/Verify \
  -d '{"phoneNumber": "09150501658", "code": "123456"}'

# 2. Add Product
curl -X POST http://localhost:5269/api/Me/Basket/Items \
  -H "Authorization: Bearer <REDACTED_TOKEN>}" \
  -d '{"itemId": "product-1", "quantity": 1}'

# 3. Checkout
curl -X POST http://localhost:5269/api/Me/Basket/Checkout \
  -H "Authorization: Bearer <REDACTED_TOKEN>}" \
  -d '{
    "addressId": "addr-1",
    "deliveryMethodId": "0",
    "paymentMethodId": "online",
    "callbackUrl": "http://localhost:3000/checkout/callback"
  }'

# 4. Simulate Sep Callback
curl -X POST http://localhost:5273/api/Payment/Callback/Sep \
  -d "RefNum=${TEST_REFNUM}&State=OK&ResCode=0"

# 5. Verify in Frontend
curl -X POST http://localhost:3000/api/payment/verify \
  -d '{"refNum": "123456", "state": "OK"}'
```

---

## 📈 Version Tracking

```
Timeline of Changes:
==================

Session 1: Payment Flow Architecture
  └─ BasketService Checkout: 1.0.4 → 1.0.5

Session 2: Order Service Integration
  └─ OrderService Status: 1.0.12 → 1.0.13

Session 3: Scope-Based Access Control
  └─ IdentityService: 1.0.5 → 1.0.6
  └─ SepidarGateway: 1.0.16 → 1.0.17

Session 4: Complete Payment Flow (THIS SESSION)
  └─ BasketService: 1.0.5 → 1.0.6 ✨
  └─ OrderService: 1.0.13 → 1.0.14 ✨
  └─ InvoiceService: 1.0.12 → 1.0.13 ✨
  └─ PaymentService: 1.0.4 → 1.0.5 ✨
  └─ IdentityService: 1.0.6 → 1.0.7 ✨
  └─ SepidarGateway: 1.0.17 → 1.0.18 ✨
  └─ Frontend: callbackUrl flow ✨
```

---

## 🚨 Known Limitations & Future Work

### **Current State:**
- ✅ Payment flow end-to-end working
- ✅ Only Sep gateway supported
- ✅ No refund endpoint (returns 501)
- ✅ No invoice sync with order status

### **Future Enhancements:**
1. Add Mellat, Zarinpal gateways
2. Implement refund flow
3. Order status → Invoice sync automation
4. Payment retry logic
5. Webhook notifications
6. Analytics & reporting

---

## 🎯 Final Checklist

Before deploying to production:

- [ ] ✅ All unit tests pass
- [ ] ✅ All integration tests pass
- [ ] ✅ Docker images build successfully
- [ ] ✅ IdentityService seed data loaded
- [ ] ✅ All health checks pass
- [ ] ✅ Payment flow tested end-to-end
- [ ] ✅ Staging smoke tests pass
- [ ] ✅ No error logs in critical paths
- [ ] ✅ HTTPS enabled in production
- [ ] ✅ Sep gateway credentials configured
- [ ] ✅ Database backups taken
- [ ] ✅ Rollback plan documented

---

## 📞 Support & Debugging

### **Common Issues:**

1. **"Service not found" error**
   - Check docker-compose is running
   - Verify network connectivity
   - Check service names in .env files

2. **"M2M token expired"**
   - Token cache is automatic
   - Check IdentityService is running
   - Verify CLIENT_ID/SECRET in .env

3. **"Payment verification failed"**
   - Check Sep gateway credentials
   - Verify callback URL is accessible
   - Check PaymentService logs

4. **"Invoice not created"**
   - Check InvoiceService is running
   - Verify sepidar.invoices.write scope
   - Check Sepidar API connectivity

---


Ready for production deployment. 🚀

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
