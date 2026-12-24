[فارسی](./REMAINING_WORK.fa.md)



---


---


```typescript
interface CheckoutBasketRequest {
}
```


---


```typescript
// create: web/server/api/payment/verify.post.ts
export default defineEventHandler(async (event) => {
  const { RefNum, ResCode, State } = getQuery(event);
  
  const result = await $fetch('/v1/api/Payment/Verify', {
    method: 'POST',
    body: { refNum: RefNum, transactionId: State }
  });
  
  return result;
});
```


---


```typescript
interface PaymentVerifyResponse {
  id: string;
  status: 'Succeeded' | 'Failed' | 'Pending';
  invoiceId: string;
  amount: number;
  transactionRef: string;
  errorMessage?: string;
}

const result = await verify<PaymentVerifyResponse>();
```


---


### Payment Flow E2E Test

**Scenario Test**:
```
```

---


|---|------|------|-------|
| 3 | Add PaymentVerifyResponse Interface | `callback.vue` | Type safety |

---


```
Frontend Flow:
┌─────────────┐
│  AddProduct │ ✅
└──────┬──────┘
       ↓
┌─────────────────┐
└──────┬──────────┘
       ↓
┌──────────────────┐
└──────┬───────────┘
       ↓
┌────────────────────────┐
│ POST /Me/Basket/Check │
└──────┬─────────────────┘
       ↓
┌──────────────────────────────┐
└──────┬───────────────────────┘
       ↓
┌──────────────────────────┐
│ Return Redirect URL      │ ✅ (AsyncOperation.paymentRedirectUrl)
└──────┬───────────────────┘
       ↓
┌──────────────────────────┐
│ User at Sep Gateway      │ 🔄 (Controlled by Bank)
│ Completes Payment        │
└──────┬───────────────────┘
       ↓
┌──────────────────────────────┐
│ POST /Payment/Callback/Sep  │
└──────┬───────────────────────┘
       ↓
┌─────────────────────────────┐
│ 3. Invoice Sync             │
└──────┬──────────────────────┘
       ↓
┌──────────────────────────────┐
│ Return Callback Response     │ ✅ (200 OK)
│ (for bank acknowledgement)   │
└──────┬───────────────────────┘
       ↓
┌────────────────────────────────┐
│ Frontend calls verify endpoint  │ ❌ NEEDED
│ GET /server/api/payment/verify │
└──────┬─────────────────────────┘
       ↓
┌─────────────────────────────────────┐
│ Display Success/Failure Page        │ ✅ (Component exists)
│ (callback.vue renders result)       │
└─────────────────────────────────────┘
```

---

## 🛠️ Development Commands

### Run Full Stack
```bash
# Terminal 1: Backend
docker compose -f ../corevia-legacy/prod/postgres/docker-compose.yml \
              -f ../corevia-legacy/prod/redis/docker-compose.yml \
              -f IdentityService/docker-compose.yml \
              -f BasketService/docker-compose.yml \
              -f OrderService/docker-compose.yml \
              -f PaymentService/docker-compose.yml \
              up --build

# Terminal 2: Frontend
cd web && npm run dev
```

### Verify User & Get Token
```bash
cd scripts/verify-user
node index.js 09150501658
```

### Test Payment Flow
```bash
# 1. Add item to basket
curl -X POST http://localhost:3000/server/api/cart/items \
  -H "Authorization: Bearer <REDACTED_TOKEN>}" \
  -d '{"itemId": "...", "quantity": 1}'

# 2. Checkout
curl -X POST http://localhost:5269/v1/api/Me/Basket/Checkout \
  -H "Authorization: Bearer <REDACTED_TOKEN>}" \
  -d '{
    "addressId": "...",
    "deliveryMethodId": "1",
    "callbackUrl": "http://localhost:3000/checkout/callback"
  }'

# 3. Simulate payment callback
curl -X POST http://localhost:5273/v1/api/Payment/Callback/Sep \
  -d "RefNum=${TEST_REFNUM}&ResCode=0&State=OK"
```

---

## ✅ Checklist - Frontend Ready to Start

- [ ] Update `useCart.ts` with deliveryMethodId + callbackUrl
- [ ] Create `server/api/payment/verify.post.ts` endpoint
- [ ] Add `PaymentVerifyResponse` interface to `callback.vue`
- [ ] Test payment flow end-to-end
- [ ] Deploy to staging

---

## 📝 Notes

- **Database**: Postgres/Redis via docker-compose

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
