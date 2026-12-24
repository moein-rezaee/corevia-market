[فارسی](./changelog.fa.md) | [English](./changelog.md)

# DidarSyncService Spec Changelog

## Unreleased (2026-09-22)

- Marked `DidarSyncService` explicitly deprecated: added a prominent deprecation banner to `README.md`/`.fa.md`, `AGENTS.md`, and `docs/specs/README.md`/`.fa.md`/`overview.md`/`.fa.md`, stating it is superseded by the Didar provider in the `corevia-sync` repository and will be removed from this monorepo in a later, separate cleanup. No source, docker-compose wiring, or IdentityService client entries were touched -- the service remains fully functional.

## Unreleased (2026-06-04)

- Limited transaction-log growth with 24-hour retention, bounded cleanup batches, and `SIMPLE` recovery on the dedicated DidarSync database. Version synchronized to `0.1.27`.
- Added bounded cleanup of inactive product snapshots and their projections while preserving the active snapshot.

- Fixed product outbox replay for failed Didar upserts:
  - Added `Keywords` to Didar product lookup criteria so existing products are found before `product/save`, preventing duplicate-code create attempts from blocking updates.
  - Changed product update routing to use `api/product/save/{id}` and append the id segment when legacy config still points at `api/product/save`.
  - Added product title fallback for empty/null `Description` so Didar save receives a non-empty description.
  - Product outbox no longer waits for the completed initial product sync marker before seeding or processing failed product histories.
  - When active projection lookup returns no product, outbox reconstructs the product input from latest failed `ProductSyncHistory` and its saved request payload, then calls `SyncSingleAsync` for another Didar upsert.
  - Order outbox remains gated by completed initial product sync readiness.
  - Added regression coverage proving failed product replay works while the initial product sync marker is incomplete.
  - `dotnet test DidarSyncService/DidarSyncService.Infrastructure.Tests/DidarSyncService.Infrastructure.Tests.csproj` passed with 15 tests.
  - Service version and main env version increased from `0.1.23` to `0.1.24`.

- Fixed Didar order checkpoint ownership after dispatch:
  - Changed order-sync readiness from Didar deal status to approved Didar invoices; a deal is now only source context and is not dispatchable by itself.
  - Added `DidarApi:InvoiceSearchEndpoint`, `DidarApi:InvoiceGetEndpoint`, and `DidarApi:ApprovedInvoiceStatuses`.
  - Added Didar accounting invoice support through `DidarApi:InvoiceListByDealEndpoint`, `DidarApi:InvoiceSellerInfoEndpoint`, `InvoiceResponse` parsing, and approved status value `Invoice`.
  - `DidarApi:AllowedOrderStatuses` is obsolete and no longer satisfies production readiness validation.
  - `DidarOrderSource` now reads invoice documents, filters approved invoice statuses, maps the invoice id as the idempotency key, and keeps the deal id only as optional context.
  - `CatalogOrderDispatcher` derives the deterministic `BasketId` from the Didar invoice id.
  - `DidarOrderSource.FetchOrdersAsync` no longer advances `SyncCursor` during fetch.
  - Added `IDidarOrderSource.AdvanceProcessedCursorAsync` and moved checkpoint advancement into `DidarOrderSyncOrchestrator` after each order reaches `Success` or `Skipped`.
  - Changed `ServiceAuth:Scope` to `catalog.read order.write` and aligned the Identity `didarsync-service` client so authenticated `OrderService` dispatch can satisfy the `order.write` policy.
  - Added regression coverage proving failed dispatched orders do not advance the durable cursor and remain retryable.
  - `dotnet test DidarSyncService/DidarSyncService.Infrastructure.Didar.Tests/DidarSyncService.Infrastructure.Didar.Tests.csproj --no-restore` passed with 24 tests.
  - `dotnet test DidarSyncService/DidarSyncService.Infrastructure.Tests/DidarSyncService.Infrastructure.Tests.csproj --no-restore` passed with 14 tests.
  - `scripts/docs/audit.sh` passed blocking checks with existing section warnings.
  - Service version and main env version increased from `0.1.18` to `0.1.23`.

- Aligned DidarSyncService Docker packaging with the repository Nexus pattern:
  - Changed Docker build and runtime base images to `${DOCKER_REGISTRY}/dotnet/*:9.0` with the default internal Nexus registry `198.51.100.155:8084`.
  - Restores now copy `NuGet.config` first, update `NexusHosted` from the `NUGET_SOURCE` build arg, and run restore with `--configfile ./NuGet.config`.
  - Added Docker Compose build args for `DOCKER_REGISTRY` and `NUGET_SOURCE`.
  - Aligned container runtime port, exposed port, compose port mapping, and healthcheck to `5276`.
  - Didar deal search now sends an empty provider `Criteria`; readiness statuses and cursor filtering are applied after the provider response so Didar server-side null-reference failures caused by unsupported criteria do not block order sync.
  - Didar order parsing now accepts case-insensitive/PascalCase deal, customer, address, and nested product code fields so real Didar response shapes can dispatch to `OrderService`.
  - Service version and main env version increased from `0.1.15` to `0.1.18`.

- Fixed Didar product write and post-initial order dispatch:
  - Removed unsupported local metadata from Didar product save/update payloads so writes use only the official `Product` fields proven by live smoke, preventing HTTP `400` from `Product.Fields` metadata shapes.
  - Normalized Didar product `UnitPrice` to an integer JSON number before save/update so CatalogService decimal prices do not trigger Didar HTTP `400` validation.
  - Preserved failed Didar product write request/response payloads in product sync history for diagnosable retry failures.
  - Hardened Didar product lookup to update only exact `Code`/`SKU`/`ProductCode` matches, preventing unrelated Didar search results from being updated with a different product code.
  - Changed background order sync gating to require completed initial product sync history instead of only an active product snapshot.
  - Added a default Didar unit fallback when the source product unit is missing.
  - Routed Didar order dispatch through authenticated `OrderService` HTTP with deterministic `BasketId` idempotency from `DidarOrderId`; DidarSyncService still does not call Sepidar order/customer/quotation endpoints directly.
  - Added `DidarSync:OrderDispatch` settings, `ORDER_BASE_URL` fallback, and `ServiceDiscovery:Services:Order`.
  - Tightened the initial product sync marker so only the latest initial batch with final successful/skipped rows and no failed/in-flight rows unlocks order/outbox work; startup initial sync throws when product failures remain.
  - Added regression coverage for exact Didar lookup matching, product payload, integer UnitPrice normalization, default unit fallback, OrderService dispatch payload, missing SKU mapping, and failed initial product sync.
  - Service version and main env version increased from `0.1.11` to `0.1.15`.

- Corrected DidarSyncService Sepidar access ownership:
  - Removed direct Sepidar API/session/header runtime path from DidarSyncService.
  - Replaced `SepidarSync` with `CatalogSync` for product reads through `CatalogService`.
  - Replaced `SEPIDAR_BASE_URL` with `CATALOG_BASE_URL` in the real service `.env`.
  - Removed direct Sepidar secrets from the DidarSync runtime contract; `LOGIN_USERNAME`, `LOGIN_PASSWORD`, and `SEPIDAR_SERIAL` must not be provisioned for DidarSyncService.
  - Changed the registered order dispatcher to fail explicitly until an internal CatalogService-backed order dispatch contract exists, so no direct Sepidar request can be sent accidentally.
  - Updated `didarsync-service` M2M seed scopes to use DidarSync operational scopes plus `catalog.read`, removing SepidarGateway scopes.
  - Cleaned real Consul keys by removing `sepidar-sync/*` and `sepidar/*`, provisioning `catalog-sync/*`, and setting `didar-sync/product-source-provider=CatalogService`; read-back confirmed the new keys.
  - Cleaned real Vault DidarSync secret path by removing direct Sepidar/Didar-Sepidar portal keys; read-back confirmed those keys were absent without printing secret values.
  - Service version and main env version increased from `0.1.10` to `0.1.11`.

- Removed the SepidarGateway runtime dependency from DidarSyncService:
  - `SepidarSync` now connects directly to the Sepidar API base URL and injects Sepidar session headers inside DidarSyncService.
  - Added direct Sepidar register/login session handling through `SepidarExtension`; Sepidar calls no longer use `ServiceDiscovery:Services:Sepidar` or internal `ServiceAuth`.
  - Product snapshot parsing treats direct Sepidar array responses as complete single-page snapshots, preventing repeated full-list pagination.
  - Product-by-code lookup can use the direct `api/Items` list and match by SKU/code when no dedicated `{code}` endpoint exists.
  - Added `SepidarProductSourceTests` coverage for direct array parsing and SKU lookup without a gateway route.
  - Service version and main env version increased from `0.1.9` to `0.1.10`.
  - Runtime remains blocked until Vault provides direct Sepidar secrets `LOGIN_USERNAME`, `LOGIN_PASSWORD`, and `SEPIDAR_SERIAL` for the DidarSync secret path.

- Fixed Sepidar product snapshot parsing and runtime endpoint alignment:
  - `SepidarProductSource` accepted array JSON responses before reading object envelope properties.
  - Added `SepidarProductSourceTests` coverage for array responses.
  - Provisioned DidarSync Consul runtime keys for production `DidarApi:AllowedOrderStatuses[0]=Won`, automatic initial product sync, order sync, outbox, cleanup, and Sepidar runtime base URL.
  - Rebuilt and restarted Docker runtime; service health is passing, but initial product sync still depends on successful downstream Sepidar/Didar payload mapping.
  - Service version and main env version increased from `0.1.8` to `0.1.9`.

- Re-ran Correction Phase 13 local verification:
  - `DidarSyncService.Infrastructure.Didar.Tests` passed with 17 tests.
  - `DidarSyncService.Infrastructure.Tests` passed with 10 tests.
  - `OrderService.Infrastructure.Tests` passed with 2 tests for the related customer resolver behavior.
  - `DidarSyncService.Api` and `OrderService.Api` builds passed with one existing shared Logging deprecation warning.
  - `scripts/docs/audit.sh` passed blocking checks; existing section warnings remain outside the DidarSyncService phase docs.
  - Runtime migration remains blocked until deployed service discovery/health and a config/secret-dependent smoke endpoint produce objective evidence.

- Implemented Correction Phase 13 Problem 05 customer lookup failure semantics:
  - `OrderService.HttpCustomerResolver` now treats `404` as lookup miss but throws `CustomerResolutionException` for CustomerService provider failures and invalid customer-create responses.
  - Direct Didar Sepidar dispatch now treats lookup `404` as miss but throws on non-success lookup/create failures, so the Didar order attempt remains retryable instead of creating a duplicate customer.
  - Added `OrderService.Infrastructure.Tests` coverage for provider failure versus lookup miss customer creation.
  - Added `DidarSyncService.Infrastructure.Tests` coverage proving a transient customer lookup failure does not call customer create or order create.
  - Service version and main env version increased from `0.1.7` to `0.1.8`.

- Implemented Correction Phase 13 Problem 04 status readiness safety:
  - Added `DidarApi:AllowAllOrderStatuses` as an explicit non-production test switch.
  - Production options validation now fails fast when `AllowedOrderStatuses` is empty or allow-all mode is enabled.
  - Didar order source returns no orders and does not advance `SyncCursor` when no readiness filter is configured.
  - Added tests for no-filter disable behavior, explicit allow-all behavior, and production validation failures.
  - Service version and main env version increased from `0.1.6` to `0.1.7`.

- Completed Correction Phase 13 Problem 03 implementation/documentation work that can be done before deployed-service sign-off:
  - Registered `ServiceDiscoveryExtension` in the DidarSync API composition root.
  - Added discovery-first Identity and Sepidar consumer config under `ServiceDiscovery:Services` while preserving `IDENTITY_BASE_URL` and `SEPIDAR_BASE_URL` compatibility fallbacks.
  - Provisioned the non-sensitive ServiceDiscovery consumer keys under the active Consul prefix.
  - Removed production-specific discovery target names from local `appsettings.json`; production target names are supplied by Consul.
  - Verified Consul config read and Vault secret read with HTTP `200`; DidarSyncService discovery still returned no checks, so full runtime migration sign-off remains blocked/incomplete.
  - Service version and main env version increased from `0.1.5` to `0.1.6`.

- Implemented Correction Phase 13 Problem 02 product automation:
  - Added `IProductSnapshotSyncRunner` to build a Sepidar snapshot and sync the active snapshot to Didar.
  - Added `DidarInitialProductSyncJob` gated by `DidarSync:Jobs:EnableInitialProductSyncOnStartup` and durable `ProductSyncHistory` initial marker.
  - Added `DidarProductSnapshotDailyHostedService` gated by `EnableProductSnapshotSchedule`, `ProductSnapshotRunAtLocalTime`, and `ProductSnapshotScheduleTimeZoneId`.
  - `HasCompletedInitialSyncAsync` now treats initial `Created`, `Updated`, or `Skipped` rows as a completed durable marker.
  - Added `DidarSyncService.Infrastructure.Tests` coverage for startup initial sync gates, durable marker skip, disabled Sepidar gate, invalid schedule validation, and scheduled daily runner execution.
  - `dotnet test DidarSyncService/DidarSyncService.Infrastructure.Tests/DidarSyncService.Infrastructure.Tests.csproj --verbosity minimal /nr:false` passed with 8 tests.
  - Service version and main env version increased from `0.1.3` to `0.1.4`.

- Implemented Correction Phase 13 Problem 01 cursor safety:
  - `IDidarOrderSource.FetchOrdersAsync` now accepts remaining new-order capacity and limits Didar page `Limit` before cursor advancement.
  - `DidarOrderSyncOrchestrator.SyncPendingOrdersAsync` fetches retry orders first and only fetches new orders for the remaining `MaxOrdersPerRun` capacity.
  - Added unit coverage proving cursor advancement is limited to the returned processable subset.
  - `dotnet test DidarSyncService/DidarSyncService.Infrastructure.Didar.Tests/DidarSyncService.Infrastructure.Didar.Tests.csproj --no-restore` passed with 12 tests.
  - Service version and main env version increased from `0.1.2` to `0.1.3`.

- Aligned service README and primary OpenSpec files with Correction Phase 13:
  - README now links Phase 13 and marks runtime migration evidence as required before cleanup/completion.
  - `overview.md`, `contracts.md`, and `acceptance.md` now document the implemented remaining-capacity cursor safety behavior, product automation jobs, Problem 03 provider read-back evidence, and remaining runtime sign-off blockers.
  - Product startup/scheduled job parity, production readiness filtering, runtime migration evidence, and customer lookup miss versus provider failure semantics were promoted into the main service specs.

- Added Correction Phase 13 OpenSpec:
  - Documents the Didar order cursor gap where fetched-but-unprocessed orders can be skipped.
  - Requires Didar product initial sync and scheduled snapshot jobs to align with the WooSyncService pattern.
  - Defines Consul/Vault migration and local config cleanup evidence before runtime migration can be marked complete.
  - Requires production-safe Didar order status/stage/marker readiness filtering.
  - Confirms WooSync is affected by customer lookup failure semantics through OrderService and assigns the shared fix to OrderService.
  - Clarified that a customer lookup miss is not a terminal create-order failure: OrderService must create the customer when enough identity data exists, while real processing/provider errors must fail and let outbox retry.

- Local open step for Correction Phase 11 was completed:
  - `dotnet test DidarSyncService/DidarSyncService.Infrastructure.Didar.Tests/DidarSyncService.Infrastructure.Didar.Tests.csproj --no-restore` ran successfully.
  - Test result: 11 passed, 0 failed, 0 skipped.
  - Phase 11 roadmap status changed from blocked test runner to `Implemented and Unit-Verified`.
  - Phase 10 still lacks a live populated `deal-get` sample, final order/customer/address/line mapping, and Sepidar verification.

- Added `DidarSyncService/docker-compose.yml` following the WooSyncService pattern:
  - Image builds with `DIDARSYNC_APP_VERSION`; fallback version increased to `0.1.2`.
  - Service uses env/appsettings bind mounts, `services`, `data`, and `messaging` networks, healthcheck on `http://localhost:8080/health`, and host port `5276`.
  - Dockerfile records `ASPNETCORE_URLS=http://+:8080` for container runtime; healthcheck uses bash TCP probing so the runtime image does not depend on apt/curl installation.

- Fixed DidarSyncService Docker startup verification:
  - Added the missing shared project references to the Dockerfile restore layer so container builds include `DataSyncExtension`, `EventBus`, `JwtSecurityExtension`, `MessagingProvider`, `ServiceAuthExtension`, `ServiceDiscoveryExtension`, `BusinessId`, and `ProviderPolicy`.
  - Added a design-time `DidarSyncDbContext` factory and a no-op runtime snapshot migration so EF Core no longer treats the current model as pending during startup migration.
  - Docker build succeeded, the service started with Docker Compose, database migrations applied successfully, and `/v1/api/health` returned HTTP 200.
  - `dotnet test DidarSyncService/DidarSyncService.Infrastructure.Didar.Tests/DidarSyncService.Infrastructure.Didar.Tests.csproj --no-restore` passed with 11 tests.

- Completed Correction Phase 12 live product smoke:
  - `product-search` and `deal-search` ran with a real Didar API key and query-string `apikey`; both returned HTTP 200.
  - `api/product/categories` returned a valid production category for write smoke.
  - `product-save` ran with official `Product` wrapper, valid `ProductCategoryId`, and test code `COREVIA-SMOKE-*`; it returned HTTP 200.
  - Product search after write returned the created product in array `Response`.
  - Sanitized request/response/summary outputs were stored in `docs/specs/integration-samples/`.
  - Live product sample had array `Response`; live deal sample had `Response.TotalCount` and empty `Response.List`; contract and acceptance were updated accordingly.
  - `DidarApiEnvelopeParser` now covers array `Response`.
  - `DidarProductGateway` sends product criteria with PascalCase keys `Code`, `SKU`, and `ProductCode`.
  - `DidarProductGateway` create/update moved to official `Product`, `ProductCategoryId`, `Unit`, and `UnitPrice` payload while keeping internal metadata under `Product.Fields`.
  - `DidarApi:ProductCategoriesEndpoint` and `DidarApi:DefaultProductCategoryId` were added to appsettings and Consul and read back.
  - Service version and main env version increased from `0.1.0` to `0.1.1`.
  - `deal-get` was skipped because `DIDAR_SMOKE_DEAL_ID` was absent.
  - Local .NET runner failed before request with `System.Net.CookieContainer`; verification was completed with curl and a temporary config file, then credential-bearing temporary files were removed.

- Expanded unit coverage for Didar manual/retry order flow:
  - `DidarOrderSource.FetchOrdersByIdsAsync` covers `deal-get`, distinct ids, `404` skip, status filtering, query-string `apikey`, minimal customer/address/line mapping, and no cursor advancement.
  - Main `DidarSyncService.Infrastructure.Didar` project builds with `dotnet build --no-restore`.
  - Test project build was previously blocked by unresolved `Microsoft.NET.Test.Sdk`, `xunit`, and `xunit.runner.visualstudio` packages with PackageSourceMapping.

- Added Didar product API alignment unit tests:
  - `DidarProductGateway` covers product lookup with `ProductSearchEndpoint`, `From`/`Limit`/`Criteria`, and query-string `apikey`.
  - Lookup response without product id, conservative save create payload, and update route/payload with product id are covered.
  - Main `DidarSyncService.Infrastructure.Didar` project builds with `dotnet build --no-restore`.

- Added minimum Correction Phase 11 unit tests:
  - `DidarApiRequestBuilder` covers adding `apikey` to query string and building search payload with configurable field names.
  - `DidarApiEnvelopeParser` covers `Response.List`/`Response.TotalCount` and lowercase/items fallbacks.
  - `DidarOrderSource` with fake `HttpClient` covers `From`/`Limit`/`TotalCount` paging, status filtering, and cursor advancement.

- Provisioned non-sensitive DidarSyncService runtime config in Consul under `nikplus/prd/didarsync-service`.
- Created DidarSyncService runtime secrets in Vault under `nikplus/sync/prd/didarsync-service` and synchronized bootstrap `.env` to the production path.
- Registered the `didarsync-service` M2M client for Identity in Consul/Vault so `ServiceAuthExtension` starts with a valid secret.

- Reviewed phase status and corrected documentation:
  - Phases 01 through 09 remain implemented, with explicit automated test and runtime verification debt.
  - Phase 10 is `Not Completed` and depends on real Didar sandbox/API key and Sepidar verification.
  - Correction Phase 11 was corrected from `Completed` to `Implemented; verification and final field mapping pending` to avoid claiming final Didar field mapping before sandbox evidence.
  - Correction Phase 12 was first recorded as preflight-only before live execution existed.
  - Remaining work for product payload, deal/order mapping, Didar status/marker, helper/parser tests, and smoke end-to-end was added to the roadmap.

- Correction Phase 12 preflight was executed:
  - `DidarSyncService.Tools.DidarSmoke` built successfully.
  - Runner stopped with exit code `2` without `DIDAR_API_BASE_URL` and `DIDAR_API_KEY`, as required.
  - Sanitized preflight summary was written to `docs/specs/integration-samples/didar-smoke-summary.sanitized.json`.

- Correction Phase 12 sandbox verification became executable:
  - Added independent Didar smoke tool project `DidarSyncService.Tools.DidarSmoke`.
  - Added read-only product and deal smoke with `From`/`Limit`/`Criteria` and query-string `apikey`.
  - Added optional `deal-get` with `DIDAR_SMOKE_DEAL_ID` and controlled `product-save` with `DIDAR_SMOKE_ENABLE_WRITE=true`.
  - Request/response/summary outputs are stored sanitized under `docs/specs/integration-samples/`.
  - Runner produces auditable sanitized summaries for missing settings and HTTP/network failures.

- Correction Phase 11 Didar API contract alignment was implemented:
  - `DidarApi` settings changed from assumed auth/header and `orders/products` paths to query-string `apikey`, product search/save, and deal search/get.
  - Added shared `DidarApiRequestBuilder` for JSON requests and query-string API key.
  - Added shared `DidarApiEnvelopeParser` for `Response`, `Response.List`, and `Response.TotalCount`.
  - Product lookup now uses search with `From`/`Limit`/`Criteria`; create/update use configurable save endpoint.
  - Didar order source moved from GET page/pageSize to POST deal search with `From`/`Limit` and `TotalCount`.
  - Exact product/deal field mapping still depends on real sanitized sandbox responses.

- Service architecture was finalized: `DidarSyncService` is a full replacement for the official Didar-Sepidar integration, not a supplement.
- Alignment review against public Didar docs was done and correction roadmap `11-didar-api-alignment-roadmap.md` was added.

- Phase 09 runtime hardening completed:
  - Added database startup initializer and retry-until-ready behavior.
  - Added `JwtSecurityExtension`, `DidarSyncRead`/`DidarSyncWrite` policies, and read/write endpoint separation.
  - Enabled `ServiceAuthExtension` for internal Sepidar `HttpClient`.
  - Registered `MessagingExtension`, `EventBusExtension`, and event auth bridge in composition root.
  - Added retention cleanup for product/order/webhook history and successful outbox.
  - Added `DidarSync:Startup`, `DidarSync:Cleanup`, `Jwt`, `Messaging`, and supplemental `ServiceAuth` settings.

- Phase 08 outbox and webhook/event fallback completed:
  - Completed `ISyncOutboxRepository` list and manual retry behavior.
  - Added `GetPageAsync` and `RetryAsync` to `SyncOutboxRepository`.
  - Added `DidarSyncOutboxHostedService` with lock, exponential backoff, and jitter.
  - Product retry is seeded from failed `ProductSyncHistory`; order retry is seeded from retryable `OrderSyncHistory` when the continuous order job is not enabled.
  - Product/order outbox defers until the initial product sync marker exists.
  - Added `GET /v1/api/outbox` and `POST /v1/api/outbox/{id}/retry`.
  - No webhook/event inbound controller was added because no confirmed provider contract existed.

- Phase 07 continuous order sync job completed:
  - Added `IDidarOrderSyncOrchestrator` and `DidarOrderSyncOrchestrator`.
  - Combined new Didar orders and retry candidates, recorded final `Success`, `Skipped`, `NotMapped`, and `Failed` history.
  - Added `DidarOrderSyncJob` through `DataSyncExtension`.
  - Added active product snapshot gate with `DidarSync:OrderSync:RequireActiveProductSnapshot`.
  - Added `POST /v1/api/orders/sync/run` and `POST /v1/api/orders/sync/{didarOrderId}`.

- Phase 06 Sepidar order dispatcher completed:
  - Added `ISepidarOrderDispatcher`, `SepidarOrderDispatchResult`, and `SepidarOrderDispatchMappingException`.
  - Added Sepidar dispatcher in `Infrastructure.Sepidar` and registered it in DI.
  - Added phone/email customer resolution, optional customer creation, fallback `DefaultCustomerId`, SKU-to-item resolution, and quotation payload creation.

- Phase 05 Didar order source completed:
  - Added provider-independent `DidarOrderSyncInput` plus customer/address/line models.
  - Added `IDidarOrderSource`, Didar order DTOs/mapper, paged source, cursor handling, allowed status filter, and fetch-by-id support.

- Phase 04 Didar product gateway and normal product sync completed:
  - Added `IDidarProductGateway` and `IDidarProductSyncOrchestrator`.
  - Added Didar HTTP gateway with configurable auth, retry, and rate-limit.
  - Added normal-only product sync from active projection.
  - Added lookup-by-code before create/update and `ProductSyncHistory` for create/update/skip/fail.
  - Added `POST /v1/api/products/sync/run` and `POST /v1/api/products/sync/{code}`.

- Phase 03 Sepidar product source and snapshot completed:
  - Added `DidarProductSyncInput`, `ISepidarProductSource`, and `IProductSnapshotBuilder`.
  - Added Sepidar product DTOs/mapper, paged full snapshot, batch, and single-product fetch.
  - Added `ProductSnapshotBuilder`, duplicate code validation, and `POST /v1/api/products/sync/snapshot`.

- Phase 02 domain and persistence completed:
  - Added entities `ProductSnapshot`, `ProductProjection`, `ProductSyncHistory`, `OrderSyncHistory`, `WebhookHistory`, `SyncOutbox`, and `SyncCursor`.
  - Added status enums, repository ports, EF implementations, `DidarSyncDbContext`, idempotency constraints, and initial migration `20260528000001_InitialDidarPersistence`.

- Phase 01 scaffold completed:
  - Added projects `Api`, `Application`, `Domain`, `Infrastructure`, `Infrastructure.Sepidar`, and `Infrastructure.Didar` to `Corevia.sln`.
  - Added initial composition root with logging, Swagger, placeholder auth policy, health endpoint, base DI, appsettings, Dockerfile, and HTTP file.
  - Scaffold build was verified successfully.

- Added baseline OpenSpect for `DidarSyncService`.
- Defined service scope: products from Sepidar to Didar and orders from Didar to Sepidar.
- Defined phased architecture similar to `WooSyncService`.
- Recorded the main difference from WooSync: product sync is only `Normal`; there is no attribute-based logic.
[فارسی](./changelog.fa.md)

## Unreleased

- DidarSync SQL Server startup now connects to `master`, creates the configured
  `SQLSERVER_DB` when it is missing, and only then applies recovery settings and
  EF migrations. This matches WooSync behavior and prevents startup failure with
  SQL error 4060 when `didarsyncdb` has not been provisioned yet.

## 0.1.26 (2026-06-18)

- Added Windows Service host lifetime so the bootstrap-installed executable completes the SCM startup handshake.
- Updated centralized configuration precedence so Vault-provided `ORDER_BASE_URL` overrides the packaged compatibility fallback.
- Synchronized `DidarSyncService.Api.csproj` and `DIDARSYNC_APP_VERSION` to `0.1.26`.
