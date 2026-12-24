[فارسی](./NETWORK_SECURITY_AUDIT.fa.md)



```
Internet
   ↓
   ├─→ identity-service:5270 ❌ (exposed)
   ├─→ catalog-service:5267 ❌ (exposed)
   ├─→ order-service:5271 ❌ (exposed)
   ├─→ payment-service:5273 ❌ (exposed)
   ├─→ customer-service:5265 ❌ (exposed)
   ├─→ invoice-service:5272 ❌ (exposed)
   ├─→ otp-service:5254 ❌ (exposed)
   └─→ notification-service:5260 ❌ (exposed)
```


```
Internet
   ↓
       │
       ├─→ basket-service (internal only)
       ├─→ identity-service (internal only)
       ├─→ catalog-service (internal only)
       ├─→ order-service (internal only)
       ├─→ payment-service (internal only)
       ├─→ customer-service (internal only)
       ├─→ invoice-service (internal only)
       ├─→ otp-service (internal only)
       └─→ notification-service (internal only)
```


|-------|-------------|-------|-------|


```bash
docker run -d --name basket-service \
  -p 5269:5269 \  # ❌ exposed to internet
  --network online-shop \
  ...
```

```bash
docker run -d --name basket-service \
  --network online-shop \  # ✅ internal only
  ...
```


### ✅ `../corevia-nikplus-ui/server/utils/api.ts`

### ✅ `test-basket-endpoints.sh`

### ✅ `deploy-basket.sh`


```bash
curl http://198.51.100.155:5269/...
# Result: Connection refused ✅
```

```bash
curl http://198.51.100.155:5280/v1/api/Me/Basket/SetPaymentMethod
```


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
