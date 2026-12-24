[فارسی](./SET_METHODS_TEST_REPORT.fa.md)



```bash
1. POST /v1/api/Me/Basket/SetPaymentMethod  → 401 ✅
2. POST /v1/api/Me/Basket/SetDeliveryMethod → 401 ✅
3. POST /v1/api/Me/Basket/SetAddress        → 401 ✅
```


### SetPaymentMethod
```typescript
// Path: ../corevia-nikplus-ui/composables/features/cart/useCart.ts:385-420
const setPaymentMethod = async (paymentMethod: number) => {
  const basket = await $fetch<BasketDto>('/api/basket/SetPaymentMethod', { 
    method: 'POST', 
    headers: { Authorization: `Bearer ${accessToken.value}` }, 
    body: { paymentMethod }  // ✅ Sends enum value (1 or 2)
  })
}
```


### SetDeliveryMethod
```typescript
// Path: ../corevia-nikplus-ui/composables/features/cart/useCart.ts:347-383
const setDeliveryMethod = async (deliveryMethod: DeliveryMethod) => {
  const basket = await $fetch<BasketDto>('/api/basket/SetDeliveryMethod', { 
    method: 'POST', 
    headers: { Authorization: `Bearer ${accessToken.value}` }, 
    body: { deliveryMethod }  // ✅ Sends enum value
  })
}
```


### SetAddress
```typescript
// Path: ../corevia-nikplus-ui/composables/features/cart/useCart.ts:292-346
const setAddress = async (addressId: string) => {
  const basket = await $fetch<BasketDto>('/api/basket/SetAddress', { 
    method: 'POST', 
    headers: { Authorization: `Bearer ${accessToken.value}` }, 
    body: { addressId }  // ✅ Sends Guid as string
  })
}
```


### Backend (BasketService v1.0.11)
1. ✅ `PaymentMethodId: Guid` → `PaymentMethod: enum` (integer)

### Frontend


```javascript
const { setPaymentMethod, setDeliveryMethod, setAddress } = useCart()

await setPaymentMethod(1)  // 1 = Online, 2 = PayInStore

await setDeliveryMethod(1)  // 1 = Standard

await setAddress('your-address-guid-here')
```


| Component | Status | Details |
|-----------|--------|---------|
| Database | ✅ | Schema migrated successfully |


## 🔍 Troubleshooting


2. **Check Network**: DevTools → Network tab
4. **Check Server**: `docker logs basket-service -f`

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
