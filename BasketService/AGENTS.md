# BasketService — Agent Guide (AI-Facing)


## 🔐 Scope-Based Access Control


## 🔗 Service-to-Service Integration

|--------|-------|--------|
| CatalogService | catalog.validate | POST /Catalog/Validate |
| CustomerService | customer.read | GET /Customer/{id} |
| OrderService | orders.write | POST /Order |
| PaymentService | — | POST /Payment |

## 🛡️ M2M Authentication

```
SERVICE_AUTH_CLIENT_ID=basket-service
SERVICE_AUTH_CLIENT_SECRET=<REDACTED_SECRET>
IDENTITY_BASE_URL=http://identity-service:5270
```

---

## ✅ Global Rules

- Follow root-level `AGENTS.md` for all global rules (TFM, Swagger, JwtSecurity, ErrorHandling, Logging, validation, Docker, compose, env/appsettings separation, etc.).
- Projects: `BasketService.Api` | `.Application` | `.Domain` | `.Infrastructure`.
- BasketService owns the mutable shopping basket of the current user. It never talks directly to SepidarGateway and never uses DataSyncExtension for its own data. Source of truth is its own Postgres database; CacheExtension may be used only as an optimization.
- Controllers:
  - `Me/Basket` surface for the current authenticated user (routes start with `/v1/api/Me/Basket`).
  - Optional admin `Basket` controller for paging through baskets.
- BasketStatus enum uses numeric values and is exposed in Swagger with Display names; values:
  - `Active = 1`, `Locked = 2`, `CheckedOut = 3`, `Expired = 4`, `Cancelled = 5`.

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
