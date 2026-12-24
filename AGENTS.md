# AGENTS - Repository Root


This file defines global agent behavior for the whole repository.
Service-specific AGENTS files can add stricter rules.

## Global Priority

1. Root AGENTS.md (this file)
2. `docs/AGENTS.md`
3. `<Service>/AGENTS.md`
4. Subfolder AGENTS (more specific path wins)

## Spec-Driven Rule

- Woo quotation-origin financial work must follow `docs/specs/woo-quotation-receipt-flow.md` and its Persian pair: publish no `OrderCreated`/financial event before quotation commit; persist one logical event identity and make consumer side effects idempotent; read both debit/credit SL and DL references from customer-scoped Consul-first configuration. The invoice/POS receipt may reference a real invoice; the quotation receipt must not fabricate one. Preserve active customer flows and leave the new flow disabled until accepted.
- Global specs are stored in `docs/specs/`.
- Service specs are stored in `<Service>/docs/specs/`.
- Frontend specs are stored in `../corevia-nikplus-ui/docs/specs/`.
- Any behavior change must update related spec files in the same change.

## Persisted Document Date Rule (Mandatory)

- Whenever an agent creates or changes a persisted business document in any service (invoice, receipt, voucher, payment notice, draft, order, or any similar record), every business-date field must be written at calendar-day precision: use the intended business date with time set to `00:00:00` (equivalent to `DateTime.Date`).
- Never write `DateTime.Now`/`DateTime.UtcNow` directly into a business `Date` field. Resolve the intended date first, then normalize it at the provider/repository write boundary. Preserve the customer/business timezone and calendar day; do not convert a date-only value through UTC in a way that shifts its day.
- Date fields on child records that represent the same business event (for example receipt drafts, POS receipt rows, and voucher header dates) must use the normalized parent business date unless their contract explicitly defines a different business date.
- Audit fields such as `CreationDate`, `LastModificationDate`, `CreatedAt`, and `UpdatedAt` are timestamps and must retain their real creation/update time; this rule must not zero their time component.
- The rule applies to every provider and every creation path, including event handlers, direct commands, POS/payment flows, standalone records, quotation flows, and provider adapters. Do not fix only the currently reported scenario.
- Add or update a regression test and the related acceptance/spec documentation for every new document write path. Before reporting completion, search all provider write paths for unnormalized business-date assignments.

## Sepidar Primary-Key Allocation Rule (Mandatory)

- For every newly inserted row in any `SepidarDB` table, call `SepidarDbWriteCoordinator.GetNextIdAsync` with the qualified `schema.table` name and that row's exact primary-key column (for example, `RPA.PartyAccountSettlement` / `PartyAccountSettlementID`). The coordinator obtains the value from `FMK.spGetNextId` using Sepidar's table-based contract.
- Never derive a primary key with `MAX(id)+1`, reuse an unrelated document ID, or use the display/document `Number` as the primary key.
- Keep a document's primary-key ID distinct from its business/display `Number`; allocate the latter according to that entity's Sepidar numbering contract.
- `FMK.spGetNextId` allocates only primary-key IDs; it does not allocate displayed document numbers. For entities using Sepidar `NumberedEntity`, allocate business numbers separately in the applicable fiscal-year/date scope, under a transaction-owned application lock, after verifying the live numbering configuration. Voucher `Number` and unique `ReferenceNumber` use the fiscal-year sequence; `DailyNumber` uses the normalized business date. Never copy `VoucherId` into any of these fields.

## Documentation Governance Rule (Mandatory)

- Global documentation standard is defined in:
  - `docs/standards/DOCUMENTATION_STANDARD.md`
  - `docs/standards/DOCUMENTATION_STANDARD.fa.md`
- All docs changes must follow that standard:
  - bilingual pairing (`.md` + `.fa.md`) for documentation files; `AGENTS.md` files are exempt,
  - reciprocal language links,
  - required sections for technical/operational docs,
  - synchronized updates with code/config changes.
- Validate documentation quality with:
  - `scripts/docs/audit.sh`
- Release/version governance (mandatory with behavior/runtime changes):
  - bump project/service version source,
  - bump main/real environment version key (not example-only files),
  - update EN/FA docs and related specs in the same change.

### Immutable release version rule (mandatory)

- Before committing any release-affecting service or package change, verify the latest published version in Nexus or the GitLab release catalog.
- Never reuse a published version. Nexus artifacts are immutable even if the current branch does not show the prior publishing commit.
- Increment the version according to the service release pattern before committing, and keep the project metadata, real `.env` version key, release registry, and authorized customer profile synchronized.
- On an immutable-artifact collision, do not retry or overwrite the same version; select the next unused version, update all synchronized sources, and publish again.
- Version uniqueness must be verified before the commit, not repaired after a failed publication.

## Minimum Spec Files Per Feature

- `overview.md`
- `contracts.md`
- `acceptance.md`
- Optional: `changelog.md`

## Runtime Config/Secret/Discovery Rule (Mandatory)

- Checked-in configuration examples are protected contract files:
  - Every API service with `.env` must keep `.env.example`; every API service with `appsettings.json` must keep `appsettings.example.json`.
  - Deleting either example file is forbidden. Replacing it with documentation, a generated artifact outside the service directory, or a real runtime file is not allowed.
  - Any code or configuration change that adds, removes, renames, changes the shape of, or changes the meaning/default of a configuration or secret key must update the corresponding `.env.example` and/or `appsettings.example.json` in the same merge request.
  - `.env.example` must remain a complete placeholder-only environment/secret key inventory. `appsettings.example.json` must remain a complete sanitized non-secret configuration model.
  - Reviewers and agents must treat example drift as an incomplete implementation, not optional documentation work.
  - `scripts/customer-config/validate-examples.rb` is a mandatory CI gate; do not bypass or weaken it when changing runtime configuration.
- Service runtime configuration must follow this standard:
  - Non-sensitive centralized config: Consul through `ConfigCenterExtension`.
  - Secrets: Vault through `SecretStoreExtension`.
  - Bootstrap merge into runtime: `ConfigLoaderExtension`.
- In every API service startup, `AddConfigLoaderExtension(...)` must run before options binding.
- Consul key naming contract:
  - Stored path format: slash-separated kebab-case.
  - Runtime binding format: colon-separated PascalCase keys in `IConfiguration`.
- Secret key naming contract:
  - Secret keys loaded from Vault/environment must be UPPER_CASE with single underscores.
  - Examples: `JWT_SECRET`, `VAULT_TOKEN`, `VAPID_PUBLIC_KEY`, `VAPID_PRIVATE_KEY`.
- `appsettings.json` keeps only non-sensitive defaults; secrets must not be hardcoded there.
- Runtime provider sync contract:
  - `.env` is the bootstrap contract for provider addresses/tokens and Vault secret selection.
  - `appsettings.json` is the local/default contract for non-sensitive runtime config and must stay aligned with Consul.
  - Consul app-config prefix format: `CONFIG_CENTER_PREFIX=<company>/<project>/<env>/<service>`.
  - Vault bootstrap format: `VAULT_MOUNT=<company>/<project>` and `SECRET_STORE_PATH=<env>/<service>`.
  - `SECRET_STORE_PATH` must be relative to `VAULT_MOUNT` and must not repeat the mount segment.
  - `SecretStore:Vault:Mount`, `SecretStore:MountPath`, and `secret-store/vault/mount` are forbidden in service `appsettings.json` and Consul app-config; Vault mount is an environment/bootstrap value.
  - Every service repo must carry a runtime-provider manifest and must run the Corevia Standards runtime-provider validator per service before build/deploy.
- Service discovery registration must be maintained in Consul for each deployed service instance with a working health endpoint.
- Service discovery registration/check metadata is operational state and must not be stored as service app-config keys under the Consul config prefix.
- Service discovery consumer targets (upstream dependencies that a service calls) must be configured under a dedicated app-config subtree named `ServiceDiscovery:Services`.
  - Structure contract: each consumer key (for example `Identity`, `Sepidar`, or any other dependency) contains discovery target names and scheme.
  - Required pattern per dependency: `ServiceName` and/or `ServiceNames` (comma-separated fallback list), plus optional `Scheme`.
  - Do not keep discovery consumer settings mixed into provider-specific sections (for example avoid placing discovery keys under `Sepidar/*` or `ServiceAuth/*`).
  - When discovery consumer config exists for a dependency, corresponding direct base-url secret keys must be removed from Vault/app-config unless an explicit spec-defined fallback is required.
  - If discovery provider is unavailable or returns no healthy endpoint, consumer resolution must gracefully fallback to the legacy environment URL key (already loaded in `IConfiguration`) when compatibility fallback is defined in service specs.
- `ASPNETCORE_ENVIRONMENT`, `ASPNETCORE_URLS`, and service `*_APP_VERSION` keys are env/bootstrap concerns and must not be migrated to Consul app-config keys.
- Base URL preservation contract (mandatory):
  - In all service `.env` files, dependency URL keys (for example `*_BASE_URL`) must never be deleted, emptied, or renamed by refactor/migration/merge conflict resolution.
  - During merge/conflict resolution, if both local and incoming changed these keys, keep a valid final `*_BASE_URL` entry for every existing dependency; default priority is incoming value unless a service spec explicitly requires local override.
  - Removal of any `*_BASE_URL` key is allowed only when the corresponding service spec is updated in the same change and explicitly states the replacement/fallback behavior.
- CI/CD contract for centralized runtime providers:
  - use one shared set of CI variables across services: `CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`, `VAULT_ADDR`, `VAULT_TOKEN`, `VAULT_MOUNT`, `SECRET_STORE_PATH`,
  - do not create per-service duplicates for these seven keys,
  - in each deploy job, derive service-specific prefix/path by appending the service suffix (for example `.../otp-service`, `.../notification-service`) when needed.
- Any change in this runtime standard must update:
  - related service docs/specs,
  - shared extension docs/specs,
  - and relevant AGENTS rules in the same change.

## Runtime Migration Flow (Mandatory)

- Any service onboarding or migration to centralized runtime configuration must follow this implementation flow:
  - audit `appsettings.json`, real `.env`, `docker-compose.yml`, `Program.cs`, and service option classes,
  - remove unused, duplicate, and dead config keys before adding new centralized keys,
  - classify every remaining runtime value as one of:
    - non-sensitive config -> Consul,
    - secret -> Vault,
    - service discovery registration/health metadata -> Consul operational registration (not app-config key/value under service prefix),
  - apply the naming contracts:
    - Consul keys: slash-separated kebab-case under the service prefix,
    - Vault secret keys: `UPPER_CASE` with single underscores,
    - Vault mount/path: `VAULT_MOUNT=<company>/<project>`, `SECRET_STORE_PATH=<env>/<service>`,
  - after local cleanup/classification, create or update centralized Consul config, Vault secrets, and Consul discovery registration before any CI/CD pipeline/deploy script change,
  - verify centralized provider readability and discovery health with real runtime credentials before any CI/CD change,
  - CI/CD changes are blocked until centralized provisioning and readability/health validation are complete,
  - verify provider access with the real runtime tokens/credentials, not by existence checks alone,
  - run `AddConfigLoaderExtension(...)` before any options binding or any extension/service registration that consumes configuration,
  - verify the merged values are available through `IConfiguration`,
  - verify service discovery registration and health endpoint in Consul,
  - run at least one real smoke test against a config/secret dependent endpoint,
  - perform a final cleanup/review of local `appsettings.json` and `.env` after migration so they only keep valid bootstrap/local defaults.
  - when server access is available, provisioning and verification must be executed against real Consul/Vault endpoints (commonly via SSH to the runtime host and localhost provider endpoints on that host).
  - migration completion requires objective evidence, not plan-only statements:
    - at least one successful Consul key read under the service prefix,
    - successful Vault read (`200`) for the service secret path,
    - service discovery check status `passing` for the target service.
  - if provisioning cannot be executed (missing access/credentials), the task must be marked as blocked/incomplete and must not be reported as fully migrated.
- Use these project templates/checklists as the default migration baseline:
  - spec templates: `docs/specs/_templates/runtime-migration-*`
  - operational checklist: `docs/RUNTIME_MIGRATION_CHECKLIST.md` and `docs/RUNTIME_MIGRATION_CHECKLIST.fa.md`
- Migration is not complete if centralized keys exist but runtime tokens cannot read them, if values are not injected into `IConfiguration`, or if discovery registration remains stale/misaligned.
- `appsettings.json` and `.env` are transition artifacts during migration, not long-term mirrors of centralized config/secrets.

## Runtime Failure Handling Rule (Mandatory)

- Silent failure is forbidden in `ConfigCenterExtension`, `SecretStoreExtension`, `ConfigLoaderExtension`, and in service startup code that depends on centralized runtime values.
- When centralized config/secret/discovery bootstrap fails, the implementation must:
  - raise an explicit exception for non-recoverable/runtime-critical failures,
  - provide a concise human-readable message that explains the failing provider/path/prefix without leaking secrets,
  - log the failure through the shared `Logging` extension,
  - surface the failure through the shared `ErrorHandling` patterns where applicable.
- Typical failures that must not be swallowed include:
  - missing required secret/config key,
  - provider authorization failures (`401`/`403`),
  - invalid Vault mount/path or Consul prefix/path,
  - bootstrap ordering mistakes that cause configuration consumers to read before injection,
  - service discovery registration/health synchronization failures.
- Fallback to local config is allowed only when the spec for that service/change explicitly defines the fallback and its operational reason. Implicit silent fallback is not acceptable.
- Explicit exception:
  - `ConfigLoaderExtension` may use fallback to local non-sensitive defaults when centralized providers are unavailable, only if the related service/shared spec explicitly defines this behavior.
  - This fallback must be observable (warning/error log), must not leak secrets, and must not hide invalid critical bootstrap contracts (for example malformed prefix/path or missing required secret after merge).

## Sepidar Gateway Access Boundary Rule (Mandatory)

- Only these services may call `SepidarGateway` directly, and only inside their bounded domain:
  - `CustomerService` for customer, customer grouping, phone/address, and administrative division concerns.
  - `CatalogService` for catalog/item concerns.
  - `InvoiceService` for invoice concerns.
  - `OrderService` for order concerns.
- Other services must call the relevant wrapper/domain service instead of `SepidarGateway`.
  - Basket and checkout flows use `CustomerService` for customer data, `CatalogService` for catalog data, `InvoiceService` for invoices, and `OrderService` for orders.
  - Payment flows may call bank/payment gateways inside `PaymentService`, but must not use `SepidarGateway` as a shortcut for customer, catalog, invoice, or order data.
- Wrapper-service hot paths must honor their published contracts. If a wrapper exposes a cache-backed lookup for another service's synchronous flow, do not add unconditional full Sepidar fetches to that default path.

## Delivery Rule

- No feature/fix is complete without:
  - implementation,
  - tests (when applicable),
  - spec update,
  - docs update.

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
