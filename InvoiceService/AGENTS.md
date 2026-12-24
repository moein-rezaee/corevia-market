# InvoiceService — Agent Guide (AI-Facing)


---

## 🔐 Scope-Based Access Control


---

## 🔗 Service-to-Service Integration


|--------|--------|

---

## 🛡️ Scope Isolation


---

## Global Rules

- Follow root-level `AGENTS.md` for all global rules.
- For every Sepidar receipt, receipt draft, voucher, payment notice, or other persisted financial document written by InvoiceService, apply the root `Persisted Document Date Rule`: business dates are calendar-day values with time `00:00:00`, while audit timestamps retain their actual time. Enforce this in every provider adapter and creation path, not only in the invoice/POS flow.
- Projects: `InvoiceService.Api` | `.Application` | `.Domain` | `.Infrastructure`.
- InvoiceService sits on top of Sepidar `Invoices` and exposes read/query endpoints and creation commands for invoices in the online shop.
- This service never persists its own invoices in a local database; source of truth is Sepidar (accessed via SepidarGateway and HttpClientRest/DataSync extensions). Any caching must use `CacheExtension`/`DataSyncExtension` in the infrastructure layer and must not change observable behaviour.
- All provider identifiers and raw Sepidar enum/status values stay internal to the Infrastructure layer. Public APIs expose GUID business identifiers and simple numeric status codes; mapping between these and upstream values lives only in adapters.
- All write endpoints (commands) must throw `NotImplementedFeatureException` and return HTTP 501 until the actual Sepidar integration is implemented.
- The Woo quotation-origin receipt is a distinct opt-in flow: see `docs/specs/woo-quotation-receipt-flow.md` and its Persian pair. It starts from OrderService's persisted-quotation event, never invoice CT, and never fabricates an invoice reference. Reuse receipt/accounting primitives while preserving the existing invoice/POS path for Samendaro and Nikplus. Receipt-voucher debit/credit SL and DL mappings for the new flow must be explicit customer-scoped Consul configuration, not guessed from previous vouchers or invoice-only values; missing mappings fail closed.
- `QuotationReceiptFlow` options binding is groundwork only, default-disabled. Do not enable or mark the Woo flow complete until a durable quotation event, persistent idempotency, gateway-marker contract, quotation-based receipt and voucher continuation, Sync checkpoint, and isolated acceptance tests exist. The existing invoice receipt voucher currently infers debit SL from historic POS/bank records and derives credit SL from the invoice; preserve that legacy behavior for active customers, but never reuse its inferred references in the new quotation flow.
- Treat receipt creation as one capability with optional **real** invoice reference: POS/invoice flow may include it, Woo quotation flow must omit it. New-flow receipt and voucher retries must be idempotent by customer/quotation/event key. Both debit and credit SL/DL references must come from the customer's Consul-first mapping and be validated before writing; never infer them from old receipts or an invoice. Keep legacy active-customer behavior isolated until tested migration.

<!-- SPEC_DRIVEN_BASELINE_2026_02_17 -->
## Spec-Driven Workflow (Baseline)

- Source of truth for specs:
  - Global and cross-service rules: `docs/specs/`
  - Service-specific specs: `<Service>/docs/specs/`
  - Frontend behavior/contracts: `../corevia-nikplus-ui/docs/specs/`
- Minimum required spec artifacts for each feature/change:
  - `overview.md` (business goal + scope)
  - `contracts.md` (HTTP/API payloads, status codes, errors)
  - `acceptance.md` (testable scenarios)
  - Optional: `changelog.md` for versioned contract changes
- Delivery rule:
  - No implementation PR is complete unless related specs are created/updated in the same change.
  - Agents must read related specs before editing code and must update specs when behavior changes.
- Agent role vs spec role:
  - AGENT files define execution behavior and coding guardrails.
  - Specs define product/API behavior contracts.
  - Agents do not replace specs; they execute according to specs.
- Runtime validation expectation:
  - For any endpoint/flow change, verify implementation, tests, and docs against `contracts.md` and `acceptance.md`.

<!-- SERVICE_SPEC_LOCATION_2026_02_17 -->
## Service Spec Location

- Service local specs live in `docs/specs/` under this service directory.
- For cross-service rules, follow root specs in `../docs/specs/`.
- If this service behavior changes, update both code and local specs in the same change.

<!-- CHANGE_GOVERNANCE_BASELINE_2026_02_17 -->
## Change Governance (Mandatory)

- For every behavior/config/deployment change, evaluate version impact and bump versions when needed.
- Version bump policy:
  - Main environment files (real/main env, not example-only) must be updated when runtime behavior or deployment artifact changes.
  - Project file version metadata must be updated when release/version tracking requires it.
  - Environment version keys and project version values must stay synchronized.
- Spec-driven update policy:
  - If change affects behavior/contract/validation/error handling, update related specs in the same change.
  - If change affects implementation workflow/rules, update relevant AGENTS docs in the same change.
- Architecture and quality policy:
  - Keep implementation aligned with Clean Code principles.
  - Preserve Clean Architecture boundaries.
  - Support CQRS and Vertical Slice patterns simultaneously in service design.
  - Do not introduce changes that couple layers in a way that breaks these patterns.
