[فارسی](./market-module-first-communication-roadmap.fa.md) | [Parent](../roadmap.md)

# Market Module-First Communication Roadmap

## Endpoint / Definition of Done
- No domain/application layer depends on another service HTTP API, URL, service discovery, or implementation.
- Bounded contexts communicate only through contracts/ports.
- Distributed Market and ApiExposer use a shared contract model.
- Distributed composition uses HTTP/event adapters, and the ApiExposer modular monolith uses in-process adapters.
- Accounting and customer-data providers are swappable, such as `SepidarRest` today and `SepidarDB` later.
- `shared/*` dependencies are replaced with `Corevia.Kit.*` packages from the Nexus platform.
- Repositories are ready to split out of the monorepo.

## Roadmap Links
- Parent: [Market Roadmap Entrypoint](../roadmap.md)
- Previous: [Market Payment/Profile Roadmap](../market-payment-profile-roadmap.md)
- Next: TBD
- Depends On: [Corevia Standards](http://gitlab.example.invalid/corevia/standards/-/blob/develop/README.md), [Market Payment/Profile Decision Log](../../decisions/market-payment-profile-decision-log.md), Corevia Kit packages
- Updates: BasketService, OrderService, PaymentService, InvoiceService, CustomerService, CatalogService, IdentityService, OTPService, NotificationService, ApiExposer, Corevia Kit adoption

## Follows
```yaml
follows:
  corevia_standards: corevia-standards@0.1.0
  roadmap_governance: roadmap-governance-standard@0.1.0
  roadmap_pattern: roadmap.create-or-update@0.1.0
  phase_execution: roadmap-phase.execute@0.1.0
```

## Purpose
This roadmap separates the clean architecture path from the fast payment path. Market, future ApiExposer, and split repositories should all rely on module-first contracts and swappable adapters.

## Scope
- Full inventory of service communication and integration-event assembly references.
- Decisions for module-first communication, composition adapters, and event/outbox policy.
- Contract packages between bounded contexts.
- Distributed and in-process adapters for different compositions.
- ApiExposer modular monolith readiness for Customer, Catalog, Order, and Invoice.
- SepidarRest/SepidarDB provider standardization.
- `shared/*` replacement with `Corevia.Kit.*`.
- Split-repo readiness.

Out of scope:
- Fast payment/profile business closure; that stays in the [payment roadmap](../market-payment-profile-roadmap.md).
- Publish, deploy, external migration, or Nexus changes without a separate gate.
- Production provider changes without separate decision and verification.

## Prerequisites
- `corevia-standards` and roadmap-phase values are available in the workspace.
- Before implementation refactor, dependent architecture decisions are recorded in this roadmap or the decision log.

## Configuration
- Controlled execution uses `corevia-market/.corevia/operations/market-module-first-communication-roadmap-phase.values.yaml`.
- Publish, deploy, external migration, Nexus mutation, and commit/push keep separate gates.

## Pattern Detection Gate
Execution Pattern: `roadmap-phase.execute`
Execution Values: `corevia-market/.corevia/operations/market-module-first-communication-roadmap-phase.values.yaml`

Before executing each phase, the agent must run `corevia-run plan --pattern roadmap-phase.execute`, report the open phase, and wait for approval.

## Minimum Prompt Contract
To start in an empty context:

```text
Follow Corevia Standard and this roadmap. Plan the next open phase only and wait for approval before execution:
corevia-market/docs/roadmaps/services/market-module-first-communication-roadmap.fa.md
```

For decision discussion only:

```text
Follow Corevia Standard and this roadmap. For now, only prepare the open decisions one by one for discussion and do not implement anything:
corevia-market/docs/roadmaps/services/market-module-first-communication-roadmap.fa.md
```

## Run / Usage
- Start each phase by running `corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/market-module-first-communication-roadmap-phase.values.yaml`.
- After human approval, update only that phase and its evidence.

## Validation / Verification
- `corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/market-module-first-communication-roadmap-phase.values.yaml`
- `ruby ../corevia-standards/validators/corevia-standards/validate.rb --target corevia-market --check-repo`

## Troubleshooting
- If dependency inventory is incomplete, do not start implementation refactor and keep Phase 1 open.
- If a change needs publish, deploy, Nexus, or production-provider mutation, split it from roadmap execution and use a separate gate.

## Decisions
- `DEC-M001` module-first communication: domain/application depends only on contracts/ports.
- `DEC-M002` composition adapter policy: distributed uses HTTP/event, ApiExposer uses in-process adapters.
- `DEC-M003` event/outbox policy: events are for notification, reconciliation, audit, and projection; not a replacement for user-facing command flow.
- `DEC-M004` ApiExposer provider model: SepidarRest/SepidarDB providers are swappable.
- `DEC-M005` shared-to-kit migration policy: `shared/*` is replaced by `Corevia.Kit.*`.
- `DEC-M006` orchestration placement: workflow belongs at composition level; a separate service requires a separate decision.

## Phases

### Phase 1 - Dependency Inventory and Coupling Map
Status: Planned

Outcome:
- The current coupling map is complete and reviewable.

Deliverables:
- Dependency map for service-to-service HTTP, event assembly references, and provider/data access
- Classification of each dependency as command, lookup, validation, notification, integration event, or provider access
- Debt list for items the payment roadmap temporarily keeps

Tasks:
- [ ] Extract `Basket -> Catalog/Customer/Order/Payment` communication.
- [ ] Extract `Payment -> Order/Invoice` communication.
- [ ] Extract `Order -> Customer` and `Identity -> OTP` communication.
- [ ] Extract `OTP -> Notification` and notification/SMS providers.
- [ ] Extract integration-event references and `shared/*` references.

Acceptance:
- [ ] Every dependency has owner, consumer, communication type, and migration risk.
- [ ] ApiExposer blockers are explicit.

Verification:
- `rg` source review and dependency-map report.

Evidence:
- Inventory report in docs/specs or this roadmap evidence section.

### Phase 2 - Architecture Decisions
Status: Planned

Outcome:
- Architecture decisions for module-first communication and composition adapters are accepted.

Deliverables:
- Decision log for `DEC-M001` through `DEC-M006`
- Impact map for the payment roadmap and ApiExposer

Tasks:
- [ ] Prepare `DEC-M001` through `DEC-M006` for discussion.
- [ ] Record each decision outcome.
- [ ] Record decision impact on later roadmap phases.

Acceptance:
- [ ] No dependent implementation refactor starts before decisions are accepted.

Verification:
- Decision log review and roadmap link review.

Evidence:
- Decision log and roadmap updates.

### Phase 3 - Contract Packages
Status: Planned

Outcome:
- Bounded contexts have versionable contracts/ports and do not depend on implementation.

Deliverables:
- Contract package plan for Customer, Catalog, Order, Invoice, Payment, Basket, OTP, and Notification
- Stable DTOs and ports for lookup, validation, and command use cases

Tasks:
- [ ] Define Customer/Catalog/Order/Invoice contracts.
- [ ] Define Payment/Basket/OTP/Notification contracts.
- [ ] Separate DTO boundaries from internal entities.
- [ ] Define versioning and compatibility policy.

Acceptance:
- [ ] Consumers can reference only the contract package.

Verification:
- Contract review and build plan.

Evidence:
- Contract package spec.

### Phase 4 - Adapter Split
Status: Planned

Outcome:
- Each port has at least a distributed and in-process adapter policy.

Deliverables:
- Distributed adapter policy for HTTP/service auth/service discovery/retry
- In-process adapter policy for ApiExposer

Tasks:
- [ ] Map current HTTP adapters to distributed adapters.
- [ ] Design in-process adapters for ApiExposer.
- [ ] Standardize timeout, retry, and error mapping.

Acceptance:
- [ ] Composition chooses the adapter, not application/domain.

Verification:
- Source review and contract-test plan.

Evidence:
- Adapter mapping spec.

### Phase 5 - ApiExposer Modular Monolith
Status: Planned

Outcome:
- ApiExposer can compose Customer, Catalog, Order, and Invoice as a modular monolith.

Deliverables:
- ApiExposer host design
- Provider selection contract for `SepidarRest` and `SepidarDB`

Tasks:
- [ ] Define the ApiExposer module composition model.
- [ ] Define provider abstraction for accounting/customer data.
- [ ] Define config-driven provider selection.
- [ ] Record database and external accounting access boundaries.

Acceptance:
- [ ] ApiExposer can be designed for REST and DB providers without changing application logic.

Verification:
- Architecture review and provider contract-test plan.

Evidence:
- ApiExposer composition spec.

### Phase 6 - Event and Outbox Standardization
Status: Planned

Outcome:
- Events do not create implementation coupling and are used for the correct side effects.

Deliverables:
- Event contract policy
- Distributed outbox and in-process dispatcher policy

Tasks:
- [ ] Separate current events from implementation assemblies.
- [ ] Define RabbitMQ/outbox for distributed mode.
- [ ] Define in-process dispatcher/local outbox for ApiExposer.
- [ ] Make notification, reconciliation, audit, and projection event-driven.

Acceptance:
- [ ] User-facing command flow is not replaced with event-only flow.
- [ ] Event contracts are independent and versionable.

Verification:
- Event contract review and test plan.

Evidence:
- Event/outbox spec.

### Phase 7 - Shared Removal and Kit Migration
Status: Planned

Outcome:
- `shared/*` dependency is removed and replaced with `Corevia.Kit.*` packages.

Deliverables:
- Migration map from shared packages to Corevia Kit
- Nexus platform package source policy

Tasks:
- [ ] Record mapping for Http, EventBus, Messaging, ServiceDiscovery, and ServiceAuth.
- [ ] Record mapping for Config, Secrets, Cache, CDC, and ErrorHandling.
- [ ] Define Nexus platform package source and version policy.
- [ ] Define migration order for split repositories.

Acceptance:
- [ ] Services can build without monorepo shared dependencies.

Verification:
- Package reference audit and build plan.

Evidence:
- Shared-to-kit migration report.

### Phase 8 - Split-Repo Readiness
Status: Planned

Outcome:
- Services and contract packages are ready for split repositories.

Deliverables:
- Repo split readiness checklist
- CI/build/package versioning policy

Tasks:
- [ ] Define independent build for each service.
- [ ] Define follows/repo metadata for target repositories.
- [ ] Record contract package release policy.
- [ ] Record compatibility and deprecation policy.

Acceptance:
- [ ] Repository split can be planned without breaking composition.

Verification:
- Dry-run build/CI plan and metadata review.

Evidence:
- Split-readiness report.

## Validation
- `roadmap.create-or-update` values pass.
- `roadmap-phase.execute` values produce a plan.
- Human-readable files have English/Persian pairs.
- No raw secrets exist in roadmap or decisions.

## Update Policy
Allowed:
- Add a phase after a decision is accepted.
- Update links, status, and evidence.
- Split phases when they have independent outcomes.

Requires decision:
- Add a dedicated orchestration service.
- Change event-only policy for command flow.
- Remove or bypass contracts/ports.
- Change the default ApiExposer provider.
- Change package source or Nexus target.

## Metadata
- Last Updated: 2026-06-16
- Status: Draft
- Version: 0.1.0

## Change Log
- 2026-06-16: Created the module-first roadmap for communication refactor and ApiExposer.

## Ownership
Product Engineering
