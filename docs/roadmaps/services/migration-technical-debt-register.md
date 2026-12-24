[فارسی](./migration-technical-debt-register.fa.md) | [Parent](../roadmap.md)

# Migration Technical-Debt Register

## Endpoint / Definition of Done
- Every technical debt left by the service migrations (extraction, DotNetArch/ABP, Kit adoption) is written down here with its owner record; nothing is skipped silently.
- A debt is removed from this register only when the work is done and the temporary construct it tracks is deleted.

## Roadmap Links
- Parent: [Market Roadmap Entrypoint](../roadmap.md)
- Previous: [DotNetArch Adoption Roadmap](./dotnet-arch-adoption-roadmap.md)
- Next: [Corevia Sync Plugin-Architecture Roadmap](./corevia-sync-plugin-architecture-roadmap.md) (its Phase 7 closes the Sync part)
- Depends On: the per-service `.corevia/operations/migration-followups.yaml` and `kit-drift.values.yaml` files, `dotnet-arch doctor`, `service-migration.validate`

## Purpose
Put the debts of all twelve migrated repositories in one place so they can be planned and closed service by service instead of being rediscovered. Compiled on 2026-10-10 from the repositories on `develop` (Sync: branch `migrate/abp-complete`).

## Scope
Per-service facts below are read from the repositories; the "leads" table comes from a text scan and has not been reviewed by a person.

## Per-service summary

| Service | Doctor warnings | Accepted kit-drift exceptions | Open follow-ups | Notes |
| --- | --- | --- | --- | --- |
| payment | DA-D03, DA-K04, DA-M05, DA-M09 | 2 (db-raw-provider-connection, jwt-own-bearer-registration) | 8 | - |
| sepidargateway | DA-D03, DA-K01, DA-K02, DA-K04, DA-M09 | 1 (swagger-own-openapi-wiring) | 17 | kit-gap: kit-gap-swagger-document-filter-hook |
| identity | DA-A04, DA-D03, DA-K02, DA-K03, DA-K04, DA-M05, DA-M09 | 2 (db-raw-provider-connection, jwt-own-bearer-registration) | 7 | kit-gap: kit-gap-jwt-standalone-validator, kit-gap-configloader-hostapplicationbuilder, kit-gap-logging-production-filters, kit-gap-health-capability |
| order | DA-A04, DA-D03, DA-K04, DA-M09 | 3 (error-own-exception-type, jwt-own-bearer-registration, package-reference:Microsoft.EntityFrameworkCore.SqlServer) | 14 | kit-gap: kit-gap-jwt-standalone-validator, kit-gap-integration-event-abstraction |
| invoice | DA-D03, DA-K04, DA-M09 | 2 (jwt-own-bearer-registration, package-reference:Microsoft.EntityFrameworkCore.SqlServer) | 12 | kit-gap: kit-gap-jwt-standalone-validator |
| customer | DA-A04, DA-D03, DA-K02, DA-K04, DA-M09 | 2 (jwt-own-bearer-registration, package-reference:Microsoft.EntityFrameworkCore.SqlServer) | 15 | kit-gap: kit-gap-jwt-standalone-validator |
| basket | DA-D03, DA-K04, DA-M09 | 3 (db-raw-provider-connection, jwt-own-bearer-registration, package-reference:Npgsql.EntityFrameworkCore.PostgreSQL) | 5 | kit-gap: kit-gap-jwt-standalone-validator |
| notification | DA-D03, DA-K04, DA-M09 | 1 (jwt-own-bearer-registration) | 6 | kit-gap: kit-gap-jwt-standalone-validator, kit-gap-configloader-hostapplicationbuilder, kit-scope-sms-and-push-extensions |
| otp | DA-D03, DA-K02, DA-K04, DA-M09 | 1 (jwt-own-bearer-registration) | 4 | kit-gap: kit-gap-jwt-standalone-validator |
| catalog | DA-D03, DA-K01, DA-K04, DA-M09 | 5 (db-raw-provider-connection, jwt-own-bearer-registration, package-reference:Microsoft.Data.SqlClient, package-reference:Microsoft.EntityFrameworkCore.SqlServer) | 8 | kit-gap: kit-gap-jwt-standalone-validator |
| gateway | DA-D03, DA-K01, DA-K04, DA-M09 | 0 | 14 | - |
| sync | CV-06, DA-D03, DA-K02 | 0 | 6 | - |

Doctor warning meanings: DA-A04 repository interfaces (async, CancellationToken, no IQueryable result), DA-D03 container runs as root, DA-K01 `Console.Write*` for diagnostics, DA-K02 sync-over-async, DA-K03 IQueryable exposed from Domain/Application, DA-K04 CORS AllowAnyOrigin, DA-M05 docs without an English/Persian pair, DA-M09 no OpenAPI snapshot under `docs/api/`, CV-06 no Docker build proof.

## Cross-cutting debts
- **Docker build proof (checklist E3, gate check 14)** is missing for every service: the Docker daemon was not available and the platform Nexus answers 401 without credentials. Needs credentials and a builder.
- **Live proof (gate check 20)**: discovery registration and health need a deployed environment with Consul; the static scan is clean.
- **DA-D03** (containers run as root) and **DA-K04** (CORS allow any origin) appear in nearly every service: one owner decision for all, then one fix per service.
- **`jwt-own-bearer-registration`** (kit-gap-jwt-standalone-validator) appears in every MCP-enabled service: `Corevia.Kit.JwtSecurity` has no standalone token validator. One Kit extension closes about ten exceptions.
- **`db-raw-provider-connection`** (Payment, Identity, Basket, Catalog): database bootstrap (CREATE DATABASE, one-time migrations, connectivity wait) is outside `Corevia.Kit.DatabaseConnection`; check whether the Kit should own it.
- **SepidarDB fixed-vendor-database exceptions** (Order, Invoice, Customer, Catalog) are reasoned and stay unless the Kit offers a vendor-database provider.
- **Gateway repositories** (Gateway, SepidarGateway) carry the security findings listed in their follow-up files; they are not Kit-adoption items but must be scheduled.
- **Graph refresh** (`knowledge-repository.graphify`) after each merge, and the status catalog row.
- **Phase E** (monorepo removal) is gated on Kit-drift and test-coverage completion of every service and needs separate human approval.

## Audit leads (not confirmed)
The scan looked for places where a service might do by hand what a Kit package already offers: a raw `HttpClient` registration, an own retry or delay loop, `Console.Write`, an own `TokenValidationParameters`, an own exception type, direct Redis. No direct Redis exists outside Sync (now removed). The remaining leads need a person to decide whether each is a Kit gap, a legitimate special case or something to move:

| Service | Leads (to be reviewed, not confirmed) |
| --- | --- |
| payment | HttpClient registration in BankGateway.IranTarakonesh, BankGateway.Sep, Infrastructure; delay/retry in VerifyPaymentCommandHandler, PaymentPostProcessingRetryWorker |
| sepidargateway | HttpClient registration in Infrastructure |
| identity | HttpClient registration in Infrastructure; Console.Write in code (DA-K01 not flagged by doctor today) |
| order | HttpClient in Infrastructure, Infrastructure.SepidarRest, Api/Program.cs; delay/retry in the outbox hosted services, OrderSepidarSyncWorker, CreateOrder/CreateWalletTopUp handlers |
| invoice | HttpClient in Api/Program.cs, Infrastructure.SepidarRest, Infrastructure; delay/retry in PosServiceClient |
| customer | HttpClient in Api/Program.cs, Infrastructure.SepidarRest |
| basket | HttpClient in Infrastructure; delay/retry in CatalogServiceClient, CustomerServiceClient |
| notification | HttpClient in WebPushService and the PushNotificationExtension DI (Kit scope item SMS/Push is already recorded) |
| otp | HttpClient in Infrastructure |
| catalog | HttpClient in Infrastructure.SepidarRest and Api/Program.cs; SepidarDbRetryPolicy (own retry policy) |
| gateway | - |
| sync | Nothing left: Woo and Didar HTTP, cron, worker logging and the configuration bootstrapper moved onto the Kit on 2026-10-10. The status-aware client (`Corevia.Kit.Http` 1.1.0) is also available for the HttpClient rows of the other services |

## Sync
Closed in 0.2.130 and recorded in `corevia-sync/docs/decisions/` (`dead-code-removal`, `adapter-structure`, `kit-adoption-debt`, `config-key-renames`). Still open: the three decision-record debts, the Docker proof, the live proof, DA-D03 and DA-K02. They are scheduled in Phase 7 of the [Sync plugin-architecture roadmap](./corevia-sync-plugin-architecture-roadmap.md).

## How to use this register
1. Pick a service, open its `migration-followups.yaml` and this row, and confirm the facts.
2. Turn the leads into follow-ups or close them with a reason.
3. Plan the fix (per service or cross-cutting), run it through the roadmap pattern, and remove the debt here when it is really gone.

## Change Log
- 2026-10-10: created from the repositories (12 services including Sync).

## Ownership
Owner: Product Engineering.

## Configuration rules (decided 2026-10-11, apply to every service)

- A configuration change must not break an installation that already runs. Consul KV keeps no history and a Vault KV v2 write replaces the whole key set of a path, so a rename or restructure is rolled out as a new versioned path (`.../<service>/v2`) in both stores, chosen by `CONFIG_CENTER_PREFIX` and `SECRET_STORE_PATH`; rollback is pointing them back. First case: corevia-sync (`docs/decisions/config-key-renames.md`).
- URLs, hosts, ports, user names, passwords, tokens and client ids/secrets live in Vault; Consul holds only non-sensitive settings.
