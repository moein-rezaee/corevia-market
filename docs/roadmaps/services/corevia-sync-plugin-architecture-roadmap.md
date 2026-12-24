[فارسی](./corevia-sync-plugin-architecture-roadmap.fa.md) | [Parent](../roadmap.md)

# Corevia Sync Plugin-Architecture Roadmap (ideal version)

## Endpoint / Definition of Done
- `corevia-sync` is a minimal hexagonal core. Every peer system (Catalog, Order, Invoice, WooCommerce, Didar, and later others) is a Kit plugin package with an explicit entity and direction (`Source` reads, `Destination` writes); a service installs only the plugins it uses.
- The sync engine lives in `Corevia.Kit.Sync.Core`; the ports live in `Corevia.Kit.Sync.Abstractions`; state uses `Corevia.Kit.Cache`.
- All technical-debt records of Sync are closed (Phase 7 is mandatory): [config key renames](http://gitlab.example.invalid/corevia/corevia-sync/-/blob/develop/docs/decisions/config-key-renames.md), [Kit adoption debt](http://gitlab.example.invalid/corevia/corevia-sync/-/blob/develop/docs/decisions/kit-adoption-debt.md), [dead code removal (stale keys)](http://gitlab.example.invalid/corevia/corevia-sync/-/blob/develop/docs/decisions/dead-code-removal.md) and the [migration technical-debt register](./migration-technical-debt-register.md).
- Multi-tenancy is a separate season (Phase 8), planned after the debts are closed.

## Roadmap Links
- Parent: [Market Roadmap Entrypoint](../roadmap.md)
- Previous: [DotNetArch Adoption Roadmap](./dotnet-arch-adoption-roadmap.md)
- Next: TBD
- Depends On: [Corevia Standards](http://gitlab.example.invalid/corevia/corevia-standards/-/blob/develop/README.md), [Corevia Bridge](http://gitlab.example.invalid/corevia/corevia-bridge/-/blob/develop/README.md), Corevia Kit packages, DotNetArch, [Technical-debt register](./migration-technical-debt-register.md)
- Updates: `corevia-sync`, `corevia-kit`

## Follows
```yaml
follows:
  corevia_standards: corevia-standards@0.1.0
  roadmap_governance: roadmap-governance-standard@0.1.0
  roadmap_pattern: roadmap.create-or-update@0.1.0
  phase_execution: roadmap-phase.execute@0.1.0
```

## Purpose
Sync's job is to keep any system in sync with any other system through the platform services. The structure delivered by the DotNetArch migration (ABP layers, one adapter project per peer system) is the first step; this roadmap turns it into a minimal core with plugins, so adding a system is adding a package and a pipeline entry, and adding nothing else.

## Scope
- Ports and plugin contract, the engine, the platform-service plugins, the WooCommerce and Didar plugins, the thin service, closing the technical debt, then multi-tenancy as its own season.

Out of scope:
- Publishing, deploying and Nexus or production changes without their own gate.
- Phase E removal of the monorepo (separate human approval).

## Prerequisites
- The merge of branch `migrate/abp-complete` and the publication of `Corevia.Kit.Cache` 1.2.0 (Phase 1).
- `corevia-standards`, `corevia-bridge`, `corevia-kit` and DotNetArch on their latest branches; clean working trees.

## Configuration
- Controlled execution uses `corevia-market/.corevia/operations/corevia-sync-plugin-architecture-roadmap-phase.values.yaml`.
- The adjustable checklist is `corevia-market/docs/roadmaps/services/corevia-sync-plugin-architecture-checklist.yaml`.
- Publish, deploy, external mutation and commit/push keep separate gates.

## Pattern Detection Gate
Execution Pattern: `roadmap-phase.execute`
Execution Values: `corevia-market/.corevia/operations/corevia-sync-plugin-architecture-roadmap-phase.values.yaml`

Before executing each phase, the agent must run `corevia-run plan --pattern roadmap-phase.execute`, report the open phase, and wait for approval.

## Minimum Prompt Contract
```text
Follow Corevia Standard and this roadmap. Plan the next open phase only and wait for approval before execution:
corevia-market/docs/roadmaps/services/corevia-sync-plugin-architecture-roadmap.fa.md
```

## Run / Usage
- Start each phase with `corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/corevia-sync-plugin-architecture-roadmap-phase.values.yaml`.
- Resume point after any interruption: the first phase whose Status is not Complete.

## Validation / Verification
- Per phase: build and tests, `dotnet-arch doctor`, `service-migration.validate` for `sync`, kit-drift, and the bilingual documentation pairs.

## Troubleshooting
- A plugin that needs a Kit capability that does not exist (status-aware HTTP, cron helper) is a Kit task first; do not work around it inside the service.

## Decisions
- Hexagonal: the core knows ports only; plugins know their peer system only.
- Direction is explicit per entity, not per system (WooCommerce is a source for orders and a destination for products and order status).
- Plugin packages are split per entity so a service takes only what it needs.
- Multi-tenancy is its own season, after the technical debt is closed.

## Checklist
The adjustable list is [corevia-sync-plugin-architecture-checklist.yaml](./corevia-sync-plugin-architecture-checklist.yaml).

## Phases

### Phase 1 - Merge the standard structure and publish the Kit cache
Status: Not started (waits for the owner's go-ahead to merge `migrate/abp-complete`)

Outcome:
- `corevia-sync` `develop` and `main` carry the ABP tree of branch `migrate/abp-complete` (0.2.130); `Corevia.Kit.Cache.* 1.2.0` is published to Nexus so CI restores it.

Deliverables:
- Merged branches, published `Corevia.Kit.Cache.* 1.2.0`, refreshed graph and catalog row

Tasks:
- [ ] Merge `corevia-kit` branch `feature/cache-sync-primitives` and publish Cache 1.2.0 (owner approval)
- [ ] Merge `migrate/abp-complete` into `develop` and `main` of `corevia-sync` (owner approval)
- [ ] Refresh the knowledge graph (`knowledge-repository.graphify`) and the status catalog row
- [ ] Delete the superseded branch `migrate/dotnet-arch` in `corevia-sync` and `corevia-pos`

Acceptance:
- [ ] Gate checks 1 and 10 pass; build and tests green in CI.

Verification:
- `dotnet build` and `dotnet test` green; `dotnet-arch doctor` zero errors; the service-migration gate for `sync`.

Evidence:
- Test output, doctor report, the Kit package versions and the owner report.

### Phase 2 - Kit.Sync.Abstractions: ports with explicit direction
Status: Not started

Outcome:
- A Kit package that defines the plugin contract: `ISyncSource<T>` (reads), `ISyncDestination<T>` (writes), receipt/status reader, state and lease ports, and a plugin manifest that declares entity and direction.

Deliverables:
- `Corevia.Kit.Sync.Abstractions` 1.0.0 with bilingual docs, specs and tests

Tasks:
- [ ] Generalise the Woo-named ports of `CoreviaSync.Domain` (`IWooCatalogWipe`, `IWooCatalogProjection*`) into capability ports
- [ ] Define the plugin manifest (system, entity, direction, capabilities) and a startup check that a pipeline names a source and a destination
- [ ] Write the package docs and specs in English and Persian, with tests
- [ ] Publish `Corevia.Kit.Sync.Abstractions` 1.0.0 (separate publish gate)

Acceptance:
- [ ] No class of the abstractions names WooCommerce, Didar or any Corevia service.

Verification:
- `dotnet build` and `dotnet test` green; `dotnet-arch doctor` zero errors; the service-migration gate for `sync`.

Evidence:
- Test output, doctor report, the Kit package versions and the owner report.

### Phase 3 - Kit.Sync.Core: move the sync engine
Status: Not started

Outcome:
- The engine (pipeline run, diff, fingerprint, checkpoint, delivery state, registries, drain/retry) lives in `Corevia.Kit.Sync.Core`; the service `Application` keeps only composition.

Deliverables:
- `Corevia.Kit.Sync.Core` with the characterisation tests and the equality proof

Tasks:
- [ ] Write characterisation tests that pin today's engine behavior first (the 106 behaviour tests are the base)
- [ ] Move `CoreviaSyncService`, `ProductDiffService`, fingerprints, checkpoint and delivery-state logic with namespaces re-mapped
- [ ] Run the engine on the Kit cache services (string, hash, set, lease)
- [ ] Prove equality: same Redis keys, same JSON payloads, same results on recorded runs

Acceptance:
- [ ] All behaviour tests pass against the Kit engine; a recorded production run produces the same state.

Verification:
- `dotnet build` and `dotnet test` green; `dotnet-arch doctor` zero errors; the service-migration gate for `sync`.

Evidence:
- Test output, doctor report, the Kit package versions and the owner report.

### Phase 4 - Plugins for the platform services
Status: Not started

Outcome:
- `Corevia.Kit.Sync.Providers.CatalogService` (product Source), `.OrderService` (pre-invoice Destination) and `.InvoiceService` (receipt status) as Kit packages built on the typed `HttpApi.Client` packages of those services.

Deliverables:
- Three plugin packages with their adapter tests

Tasks:
- [ ] Confirm that every service exposes a published `HttpApi.Client` (Catalog, Order, Invoice) or add the missing client
- [ ] Move the three adapters from `CoreviaSync.Infrastructure.*` into packages, keeping the adapter tests
- [ ] Register them by manifest so a service adds only the plugins it uses

Acceptance:
- [ ] `corevia-sync` references no adapter project for these three systems.

Verification:
- `dotnet build` and `dotnet test` green; `dotnet-arch doctor` zero errors; the service-migration gate for `sync`.

Evidence:
- Test output, doctor report, the Kit package versions and the owner report.

### Phase 5 - Plugins for WooCommerce and Didar, split by entity
Status: Not started

Outcome:
- `Corevia.Kit.Sync.Providers.WooCommerce` (client, auth, errors) with `.Products.Destination`, `.Orders.Source`, `.Orders.Destination` (status update); `Corevia.Kit.Sync.Providers.Didar` with `.Products.Destination`, `.Invoices.Source`. Models and mappers stay inside each plugin (anti-corruption).

Deliverables:
- Status-aware Kit HTTP, the WooCommerce and Didar plugin packages, contract tests

Tasks:
- [x] Extend the Kit REST client with status-aware responses (400/404/429/5xx, body): done as `IHttpRestExchangeClient` in `Corevia.Kit.Http` 1.1.0 and used by the Woo and Didar adapters (typed WooCommerce/Didar clients remain a plugin-phase option)
- [ ] Pin current Woo/Didar behavior with contract tests before moving anything (batching, AIMD pacing, parent/child rules)
- [ ] Move the adapters entity by entity; each move keeps the adapter tests green
- [ ] Move the Woo maintenance jobs (full reset, reconciliation) with the Woo plugin

Acceptance:
- [ ] A customer who only syncs products installs no order or invoice code.

Verification:
- `dotnet build` and `dotnet test` green; `dotnet-arch doctor` zero errors; the service-migration gate for `sync`.

Evidence:
- Test output, doctor report, the Kit package versions and the owner report.

### Phase 6 - Thin core service
Status: Not started

Outcome:
- `corevia-sync` is the host, the pipeline configuration and the plugin selection; the ABP layers stay (Domain.Shared, Domain, Application, Infrastructure, Api) but are thin.

Deliverables:
- Thin `corevia-sync`, updated `.net-arch/`, doctor, kit-drift and gate reports

Tasks:
- [ ] Remove the adapter projects and the engine code from the repository
- [ ] Update `.net-arch/`, the profile exceptions, tests, docs and the roadmap checklist
- [ ] Run `dotnet-arch doctor`, the service-migration gate and kit-drift

Acceptance:
- [ ] Doctor 0 errors, kit-drift 0 findings, gate green except the items that need a deployed environment.

Verification:
- `dotnet build` and `dotnet test` green; `dotnet-arch doctor` zero errors; the service-migration gate for `sync`.

Evidence:
- Test output, doctor report, the Kit package versions and the owner report.

### Phase 7 - Technical-debt closure (mandatory, blocks the close)
Status: Not started

Outcome:
- Every item of the technical-debt records is closed or consciously re-dated by the owner: `corevia-sync/docs/decisions/config-key-renames.md`, `corevia-sync/docs/decisions/kit-adoption-debt.md`, `corevia-sync/docs/decisions/dead-code-removal.md` (stale keys) and the register `migration-technical-debt-register.md`.

Deliverables:
- Closed debt records, installer templates and customer profiles with the new keys, Docker and live proofs

Tasks:
- [ ] Rename the configuration keys with read-new-then-old fallback, bump `schemaVersion`, update the installer templates and customer profiles (ItPaj, Charmsho and the others), remove the old keys one release later
- [ ] Remove the dead keys from the installer templates
- [x] Add a cron/interval helper to Kit JobScheduling and use it: done as `CronSchedule` and the `Cron` job option in `Corevia.Kit.JobScheduling` 1.1.0
- [ ] Resolve DA-D03 (non-root container) and DA-K02 (sync-over-async) and record Docker and live proofs

Acceptance:
- [ ] No open item remains in the three decision records; the register shows Sync as closed.

Verification:
- `dotnet build` and `dotnet test` green; `dotnet-arch doctor` zero errors; the service-migration gate for `sync`.

Evidence:
- Test output, doctor report, the Kit package versions and the owner report.

### Phase 8 - Season 2 - Multi-tenancy
Status: Not started (a separate season; starts only after Phase 7 and an owner decision on the SaaS Multi-Tenancy Roadmap)

Outcome:
- One CoreviaSync deployment serves several tenants: each tenant has its own plugin set, configuration, secrets, pipelines and state, isolated from the others.

Deliverables:
- Multi-tenancy design record, implementation and isolation tests

Tasks:
- [ ] Tenant model: tenant id resolution (host, token claim or job parameter), tenant registry and lifecycle (create, suspend, delete)
- [ ] Isolation: per-tenant cache keys or Redis database, per-tenant Vault path and Consul prefix, per-tenant locks and checkpoints, no shared mutable state
- [ ] Per-tenant pipelines and plugin selection, per-tenant limits and rate pacing (WooCommerce/Didar quotas)
- [ ] Observability and audit per tenant (logs, metrics, delivery state, problem-product report)
- [ ] Migration of existing single-tenant installations (the current `customer-key` / `workflow-key` become the default tenant)
- [ ] Align with the SaaS Multi-Tenancy Roadmap referenced by the master roadmap (data-isolation model, tenant lifecycle ownership, per-tenant MCP scoping are architecture decisions, not a drop-in pattern)

Acceptance:
- [ ] Two tenants run side by side with different plugin sets and cannot read or lock each other's state (proved by tests).

Verification:
- `dotnet build` and `dotnet test` green; `dotnet-arch doctor` zero errors; the service-migration gate for `sync`.

Evidence:
- Test output, doctor report, the Kit package versions and the owner report.

### Phase 9 - Close
Status: Not started

Outcome:
- Roadmap closed, status catalog and the technical-debt register updated, owner report delivered.

Deliverables:
- Owner report, updated status catalog and technical-debt register

Tasks:
- [ ] Update the status catalog row and the master roadmap links
- [ ] Deliver the owner report with lessons
- [ ] Feed new general lessons into corevia-standards patterns

Acceptance:
- [ ] Every earlier phase is Complete.

Verification:
- `dotnet build` and `dotnet test` green; `dotnet-arch doctor` zero errors; the service-migration gate for `sync`.

Evidence:
- Test output, doctor report, the Kit package versions and the owner report.

## Update Policy
- Edit the English and Persian files together; tick the checklist with evidence only.

## Change Log
- 2026-10-10: created (ideal plugin architecture, technical-debt closure as a mandatory phase, multi-tenancy as a separate season).

## Ownership
Owner: Product Engineering.
