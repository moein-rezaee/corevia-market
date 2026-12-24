# OrderService — Agent Guide (AI-Facing)

## Scope

- Follow root-level `AGENTS.md` and `docs/AGENTS.md`.
- Projects: `OrderService.Api` | `.Application` | `.Domain` | `.Infrastructure`.
- For Woo-origin quotations, follow `docs/specs/woo-quotation-receipt-flow.md` and its Persian pair. OrderService owns the direct-`SepidarDB` quotation and must emit a dedicated, reliably delivered event only after persistence; the generic best-effort `OrderCreated` event and invoice CT are not sufficient to start a financial receipt flow. Do not alter existing non-Woo order behavior by default.
- Do not emit `OrderCreated` before the quotation transaction commits. For Woo financial work, one persisted quotation must map to one durable logical event ID across request retries, publisher restarts, and publish retries. A delivery may repeat, so require consumer idempotency too; do not promise physical exactly-once broker delivery. If quotation and outbox cannot share a proven atomic store/transaction, specify and test a durable reconciliation path for committed quotations with missing events.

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

## Change Governance

- Version and main env keys must stay synchronized when behavior/runtime changes.
- Keep Clean Architecture boundaries intact.
