[فارسی](./market-payment-profile-roadmap.fa.md) | [Parent](./payment-platform-roadmap.md)

# Unified Market Payment and Nikplus UI Roadmap

## Purpose
This roadmap is the single source for Market payment and Nikplus UI work so backend, frontend, SMS, invoice, receipt, and balance behavior are not documented separately.

## Scope
- Wallet top-up, online checkout, receipt creation, invoice creation, success SMS, and read-only balance refresh.
- Payment result UI, account overview, wallet, invoice list, and proforma list.
- Shared ServiceDiscovery rollout and backend service version bumps.

Out of scope:
- Direct accounting writes for account balance; Market only refreshes the read side.
- Production Consul/Vault changes without a separate operational gate.

## Prerequisites
- Backend, frontend, and Kit MRs must be based on `develop` and conflict-free.
- SMS templates `206405` and `180507` must exist in the SMS panel.

## Configuration
- Execution uses `.corevia/operations/market-payment-profile-roadmap.values.yaml` and `.corevia/operations/market-payment-profile-roadmap-phase.values.yaml`.
- SMS and discovery must come from Consul/Vault/runtime. Static values must not replace catalog/service resolution.

## Definition of Done
- Wallet top-up creates no order, proforma, or invoice after successful payment; it only creates a standalone receipt in InvoiceService, sends receipt SMS template `206405`, and refreshes account balance from the read side.
- Online checkout creates an OrderService order/proforma before the gateway; after successful payment it creates the standalone receipt first, then creates the invoice from that proforma, sends invoice SMS template `180507`, and refreshes balance read-only.
- PaymentService resolves BusinessId and PolicyId through the shared rules and Catalog resolution; hard-coded substitutes must not replace the resolver.
- Market `shared/ServiceDiscoveryExtension` and the matching `corevia-kit` ServiceDiscovery package stay aligned, and every impacted backend service has a fresh publish version.
- Payment result and profile UI use friendly copy, real deep links, refreshed balance/invoice/proforma data, green paginated invoice cards, and understandable Persian profile-edit errors.
- Backend and frontend MRs pass version, documentation, and spec gates without open conflicts.

## Canonical Flows

### Wallet Top-Up
1. UI sends only confirmed amount, provider, returnUrl, and callbackUrl.
2. PaymentService starts the payment and redirects to the gateway.
3. On success, PaymentService creates a standalone receipt in InvoiceService.
4. SMS template `206405` is sent with the registered amount and read-only balance.
5. UI refreshes balance and related lists with `paymentId`.

### Online Checkout
1. Basket/Order creates the order/proforma in OrderService before the gateway.
2. PaymentService starts payment for that order.
3. On success, the standalone receipt is created first.
4. InvoiceService then creates the invoice from the existing proforma/order.
5. Only invoice SMS template `180507` is sent.
6. UI refreshes and links the invoice, proforma, and account balance.

## Done
- [x] Wallet and online checkout flows are separated.
- [x] Online checkout backend order is `Receipt -> Invoice`.
- [x] SMS policy is split by flow.
- [x] SMS/customer-balance failures no longer fail completed receipt/invoice orchestration.
- [x] Backend/SMS balance source uses `AccountingRemainder -> RemainderWithoutCheque -> CreditRemainder -> 0`.
- [x] Receipt descriptions are Persian and receipt draft numbers are bounded and stable.
- [x] UI balance uses the same source order and green/red/neutral state themes.
- [x] Payment result copy and deep links were cleaned up.
- [x] Registered invoice list is paginated, green, and hides returns/financial transactions from user tabs.
- [x] Profile edit errors map to understandable Persian messages.
- [x] Market `ServiceDiscoveryExtension` ignores loopback endpoints.
- [x] Matching `corevia-kit` ServiceDiscovery change is prepared.
- [x] Backend services impacted by the shared extension have fresh publish versions.

## Remaining
- [ ] Merge and publish the Kit MR for `Corevia.Kit.ServiceDiscovery.Core 1.0.1`.
- [ ] Merge the backend MR with service version bumps so all impacted services build/deploy without immutable image conflicts.
- [ ] Merge the frontend MR only if separate UI roadmap links remain, deleting the split UI roadmap and pointing to this roadmap.
- [ ] After deploy, smoke wallet top-up: receipt, SMS `206405`, balance refresh, UI display.
- [ ] After deploy, smoke online checkout: proforma, receipt, invoice, SMS `180507`, result links, refreshed lists.
- [ ] If discovery still uses fixed fallback, fix the operational CustomerService Consul registration to an inter-container reachable endpoint.

## References
- Payment rule spec: [market-payment-profile-payment-rule.md](../specs/market-payment-profile-payment-rule.md)
- Runtime reconciliation spec: [market-payment-profile-runtime-reconciliation.md](../specs/market-payment-profile-runtime-reconciliation.md)
- UI checkout/result/profile spec: `corevia-nikplus-ui/docs/specs/checkout-flow/contracts.md`
- Module-first roadmap: [market-module-first-communication-roadmap.md](./services/market-module-first-communication-roadmap.md)
- Payment platform master roadmap (coordination with the PaymentService repo migration and IranTarakonesh provider): [payment-platform-roadmap.md](./payment-platform-roadmap.md)

## Run / Usage
- Use this roadmap and the linked specs above as the source of truth.
- After each merge/deploy, smoke wallet top-up and online checkout against the Definition of Done.

## Validation / Verification
- `scripts/docs/enforce-change-policy.sh --ci origin/develop`
- Live wallet top-up smoke: standalone receipt, SMS `206405`, refreshed balance, and UI display.
- Live online checkout smoke: proforma, receipt, invoice, SMS `180507`, result links, and refreshed lists.

## Troubleshooting
- If receipt/invoice is complete but SMS fails, the successful payment must not fail; check notification state and retry.
- If balance is zero or inconsistent, verify `AccountingRemainder -> RemainderWithoutCheque -> CreditRemainder -> 0` in backend and UI.
- If discovery uses a fixed fallback, fix the Consul service registration instead of making the fixed value primary.

## Change Log
- 2026-07-02: Consolidated split backend/frontend payment roadmaps into this single roadmap, removed test/debug loop content, and added one Definition of Done.
- 2026-09-14: Reparented this roadmap from the market root entrypoint to the [payment platform master roadmap](./payment-platform-roadmap.md), after the PaymentService repo/infrastructure/provider roadmap (`payment-service-repo-migration-roadmap`) split off as an independent sibling roadmap.

## Ownership
Product Engineering, Backend Engineering, Frontend Engineering
