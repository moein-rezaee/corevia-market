[فارسی](./13-sync-correctness-and-runtime-migration.fa.md) | [English](./13-sync-correctness-and-runtime-migration.md)

# DidarSyncService Sync Correctness And Runtime Migration OpenSpec

## Metadata

- Last Updated: 2026-06-02
- Owner: DidarSyncService / Platform Engineering
- Status: In Progress - Problems 01, 02, 04, and 05 implemented and locally verified; Didar product write payload and OrderService dispatch path corrected; deployed discovery/smoke sign-off still blocked
- Version: 0.1.15

## Purpose

This OpenSpec records the corrective work required before `DidarSyncService` can be treated as a safe replacement for the official Didar-Sepidar integration. It is based on the local service review done on 2026-05-31 and on the existing `WooSyncService` orchestration pattern.

## Scope

In scope:

- Didar order cursor safety and batch completeness.
- Product snapshot/startup/scheduled sync behavior aligned with `WooSyncService`.
- Runtime config and secret migration to Consul/Vault with local cleanup.
- Allowed Didar order status/stage/marker configuration.
- Shared customer resolve/create failure handling through `OrderService` where it affects WooSync and DidarSync order creation.

Out of scope:

- Attribute-based WooSync product logic; Didar product sync remains normal/simple only.
- Final Didar deal field mapping that still depends on a populated `deal-get` sample.
- Reporting migration complete without objective Consul/Vault/discovery evidence.

## Reviewed Baseline

- `WooSyncService.Infrastructure.DependencyInjection` registers `WooInitialProductSyncJob`, `WooOrderSyncJob`, daily product snapshot, startup product refresh, and outbox hosted services.
- `WooInitialProductSyncJob` builds a snapshot and processes active projections through the product orchestrator when enabled.
- `WooSyncOutboxHostedService` defers product/order replay behind the initial sync marker, avoids order outbox processing when the order job is enabled, and retries with lock/backoff.
- `WooSyncService` dispatches orders through `OrderService` by sending `customerPhone`, `customerEmail`, customer names, address fields, and line items.
- `OrderService.HttpCustomerResolver` currently returns `null` for CustomerService non-success/network/timeout lookup failures, then `GetOrCreateCustomerAsync` may create a new customer. This means the duplicate-customer risk affects WooSync orders and any Didar flow that uses `OrderService`.

## Confirmed Problems

### Problem 01 - Didar Order Cursor Can Advance Past Unprocessed Orders

Severity: Critical

Original behavior:

- `DidarOrderSyncOrchestrator.SyncPendingOrdersAsync` fetches retry candidates and all new Didar orders, merges them, then processes only `MaxOrdersPerRun`.
- `DidarOrderSource.FetchOrdersAsync(changedAfter: null, ...)` advances `SyncCursor` to the maximum fetched `UpdatedAt`/`CreatedAt` before the orchestrator processes the truncated batch.

Impact:

- If Didar returns more new orders than `MaxOrdersPerRun`, orders beyond the processing limit can be skipped permanently because the cursor already moved past them.

Implemented correction:

- `DidarOrderSyncOrchestrator` fetches retry candidates first and requests new orders only for the remaining `MaxOrdersPerRun` capacity.
- `IDidarOrderSource.FetchOrdersAsync` accepts the remaining new-order capacity and limits the Didar page `Limit` before cursor advancement.
- Retry/manual candidates fetched by id remain cursor-neutral.

Acceptance:

- With 250 new orders and `MaxOrdersPerRun=100`, three job iterations process all 250 without gaps.
- A failed order remains retryable without blocking cursor movement for later successfully processed orders when the chosen checkpoint policy allows it.
- Unit/integration tests prove that cursor value equals the latest processed new order, not the latest fetched-but-dropped order.

### Problem 02 - Product Snapshot/Initial Sync Scheduling Is Incomplete

Severity: High

Implementation status: Implemented on 2026-06-01; build, Docker health verification, and targeted initial/scheduled product sync tests completed.

Original behavior:

- `DidarSync:Jobs:EnableInitialProductSyncOnStartup`, `EnableProductSnapshotSchedule`, `ProductSnapshotRunAtLocalTime`, and `ProductSnapshotScheduleTimeZoneId` exist in options/config.
- Only `DidarOrderSyncJob` is registered through `DataSyncExtension`.
- Product snapshot and product sync run only through manual API endpoints and failed product replay through outbox after initial sync has already completed.

Implemented correction:

- Added a Didar initial product sync job equivalent to the WooSync pattern:
  - build Sepidar snapshot,
  - sync active projections to Didar,
  - record an objective initial-sync marker in durable state.
- Added a daily/scheduled product snapshot job equivalent to WooSync daily snapshot behavior, controlled by `EnableProductSnapshotSchedule`, local time, and time zone.
- Kept Didar-specific implementation normal/simple product only.
- Outbox order/product replay continues to defer until the durable initial product sync marker is present.

Acceptance:

- Enabling startup initial sync builds a snapshot and runs product sync once.
- Enabling the product snapshot schedule runs snapshot/product sync at the configured local time.
- Disabling both settings prevents automatic product sync while manual endpoints still work.
- Tests cover enabled/disabled gates and avoid duplicate initial sync.

### Problem 03 - Runtime Config And Secret Migration Sign-Off

Severity: Critical

Implementation status:

- Real `DidarSyncService.Api/.env` now keeps runtime provider bootstrap values and compatibility fallback base URLs.
- Service credentials and Didar API/portal secrets are provisioned in Vault and were read successfully on 2026-06-01.
- Non-sensitive runtime settings are provisioned under the active Consul prefix and were read successfully on 2026-06-01.
- `ServiceDiscovery:Services` consumer config for Identity is wired locally and provisioned in Consul; Sepidar traffic is direct and must not use SepidarGateway discovery.
- `IDENTITY_BASE_URL` and `SEPIDAR_BASE_URL` remain in the real `.env` as compatibility fallbacks, matching the base URL preservation contract; `SEPIDAR_BASE_URL` must point to the direct Sepidar API.
- Service/project version and main env version are synchronized at `0.1.10`.
- Direct Sepidar runtime is blocked until `LOGIN_USERNAME`, `LOGIN_PASSWORD`, and `SEPIDAR_SERIAL` are provisioned in Vault for the DidarSync secret path.
- The service still lacks a passing Consul discovery registration/check, so final runtime migration sign-off remains blocked.

Completed pre-deploy correction:

- Classified every value:
  - Consul app-config: non-sensitive operational settings such as job gates, intervals, retry limits, retention, Didar endpoint paths, search field names, allowed statuses/stages/markers, default category id when not considered sensitive.
  - Vault secrets: `DIDAR_API_KEY`, portal credentials if still needed, DB passwords, JWT secret, service auth client secret, provider tokens, and any credential-like value.
  - Environment/bootstrap only: `ASPNETCORE_ENVIRONMENT`, `ASPNETCORE_URLS`, `DIDARSYNC_APP_VERSION`, `CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`, `VAULT_ADDR`, `VAULT_TOKEN`, `SECRET_STORE_PATH`, and dependency `*_BASE_URL` compatibility fallbacks.
- Removed service/runtime secrets from the real `.env` after Vault provisioning/read-back; provider bootstrap tokens remain env/bootstrap concerns.
- Kept only safe non-sensitive local defaults in `appsettings.json`, with centralized overrides supplied by Consul.
- Preserved dependency base URL fallback keys because the specs still define compatibility fallback behavior.

Completion evidence required:

- Successful Consul read under `nikplus/prd/didarsync-service` or the active runtime prefix: completed on 2026-06-01 with HTTP `200`.
- Successful Vault read (`200`) under the DidarSyncService secret path: completed on 2026-06-01 with HTTP `200`.
- Service starts and confirms merged values through `IConfiguration`: pending deploy/startup verification.
- Consul service discovery registration/check for DidarSyncService is `passing`: blocked; current Consul discovery query returns no `didarsync-service` checks.
- At least one smoke endpoint depending on config/secret succeeds: pending service availability.

Blocked state:

- Runtime migration remains `Blocked/Incomplete` until the deployed service is reachable, merged configuration is verified through the running service, the Consul discovery check is `passing`, and a config/secret-dependent smoke endpoint succeeds.

### Problem 04 - Didar Order Status/Marker Filter Is Not Operationally Safe

Severity: High

Implementation status: Implemented on 2026-06-01 for status-based readiness safety; final real Didar stage/custom-marker mapping still depends on a populated deal sample.

Current behavior:

- `DidarApi:AllowedOrderStatuses` is empty in local defaults, but empty no longer means all statuses pass.
- When no allowed statuses exist and `DidarApi:AllowAllOrderStatuses=false`, the order source returns no orders, does not call Didar, and does not advance `SyncCursor`.
- `DidarApi:AllowAllOrderStatuses=true` is an explicit non-production test mode and production options validation rejects it.
- The final production Didar status/stage/custom marker mapping is not yet proven by a populated deal sample.

Implemented correction:

- Added `DidarApi:AllowAllOrderStatuses` with a default of `false`.
- Added production options validation that fails fast when `AllowedOrderStatuses` is empty or allow-all mode is enabled.
- Updated order source filtering so no-readiness-filter mode returns no orders without advancing the cursor.
- Added tests for no-filter disable behavior, explicit allow-all fetch behavior, and production validation failures.

Remaining correction:

- Define the real Didar readiness gate beyond status if production requires stage, pipeline, custom field, or marker.
- Store the final non-sensitive allowed values under Consul app-config.

Acceptance:

- Production startup fails fast with a clear non-sensitive message if no order readiness filter is configured.
- Test/local environments may allow all statuses only through `DidarApi:AllowAllOrderStatuses=true`, which is documented in this spec and rejected in production.
- With no allowed statuses and allow-all disabled, source fetch returns no orders and leaves `SyncCursor` unchanged.

### Problem 05 - Customer Lookup Miss Must Create; Processing Errors Must Retry

Severity: High

Implementation status: Implemented on 2026-06-02 for OrderService customer resolver failure classification and the direct Didar-to-Sepidar dispatcher.

Original behavior:

- Didar direct Sepidar dispatcher treats non-success customer lookup as `null` and may create a customer.
- WooSync sends orders to `OrderService`; `OrderService.HttpCustomerResolver` also returns `null` for CustomerService non-success/network/timeout lookup failures, then `GetOrCreateCustomerAsync` may create a customer.

Impact:

- A transient CustomerService/Sepidar lookup outage can be interpreted as a normal customer lookup miss, causing duplicate customer creation or hiding the real retryable failure.
- Because WooSync already routes through `OrderService`, the shared fix must be in `OrderService` for WooSync.

Implemented correction:

- In `OrderService`, customer lookup miss is not a final failure:
  - A successful empty lookup or `404` means the customer does not exist yet, so order creation must continue by creating the customer.
  - `OrderService` must not return a terminal "customer not found" result for create-order flows when enough customer identity data exists to create the customer.
- In `OrderService`, provider/processing errors are distinct from lookup misses:
  - `408`, `429`, `5xx`, timeout, network failure, auth/provider failure, malformed provider response, customer create failure, catalog/product resolve failure, or Sepidar order create failure must fail the create-order request.
  - These failures must be observable and retryable by the caller/outbox; they must not be converted to `null`, `NotMapped`, or a successful-but-incomplete order.
- `OrderService.HttpCustomerResolver` now throws a typed `CustomerResolutionException` for CustomerService provider failure and invalid customer-create responses so order creation fails instead of creating a duplicate customer.
- The direct `DidarSyncService.Infrastructure.Sepidar.SepidarOrderDispatcher` now treats `404` as lookup miss and throws on non-success lookup/create failures, so the order attempt is recorded as retryable `Failed` by the Didar orchestrator.
- DidarSync still uses the direct Sepidar dispatcher in this phase; moving dispatch fully through `OrderService` remains a future architectural option, not a blocker for the failure semantics correction.

Acceptance:

- Woo order create with CustomerService `500` does not call customer create and is retried.
- Woo order create with CustomerService `404` can create a customer when create policy is enabled.
- Woo order create with a successful empty customer lookup creates a customer and then creates the order.
- If customer creation fails after a lookup miss, order creation fails and WooSync outbox retries.
- Didar order create follows the same lookup-miss-create versus processing-error-retry behavior, either by using `OrderService` or by matching the same contract in its dispatcher.

## Implementation Plan

1. Add unit tests for the cursor gap before changing code.
2. Correct Didar order source/orchestrator cursor ownership and new-order batching.
3. Add Didar initial product sync and scheduled snapshot jobs using the WooSync pattern.
4. Add production-safe readiness filter validation for Didar order dispatch.
5. Fix `OrderService.HttpCustomerResolver` to classify provider failures separately from not found, and update WooSync tests through the `ProcessWooOrder` path.
6. Align Didar order dispatch with `OrderService` or duplicate the same failure classification with explicit tests.
7. Execute the runtime migration flow against real Consul/Vault/discovery endpoints, then clean local config files.
8. Update `overview.md`, `contracts.md`, `acceptance.md`, and changelogs in every affected service.

## Validation / Verification

- `dotnet test` for Didar source/orchestrator cursor behavior: passed on 2026-06-02 with 17 tests in `DidarSyncService.Infrastructure.Didar.Tests`.
- `dotnet test` for Didar product startup/schedule job gates: passed on 2026-06-02 with 10 tests in `DidarSyncService.Infrastructure.Tests`.
- `dotnet test` for `OrderService` customer resolver provider-unavailable behavior: passed on 2026-06-02 with 2 tests in `OrderService.Infrastructure.Tests`.
- `dotnet test WooSyncService/WooSyncService.Infrastructure.Sepidar.Tests/WooSyncService.Infrastructure.Sepidar.Tests.csproj --no-restore`: passed on 2026-06-02 with 1 test proving `ProcessWooOrderAsync` returns retryable `ProviderUnavailable` when `OrderService` fails after successful catalog verification.
- DidarSync order processing test proving no customer/order dispatch occurs on transient lookup failure.
- `dotnet build DidarSyncService/DidarSyncService.Api/DidarSyncService.Api.csproj --no-restore`: passed on 2026-06-02 with one existing shared Logging deprecation warning.
- `dotnet build OrderService/OrderService.Api/OrderService.Api.csproj --no-restore`: passed on 2026-06-02 with one existing shared Logging deprecation warning.
- `scripts/docs/audit.sh`: passed blocking checks on 2026-06-02; existing section warnings remain outside the DidarSyncService phase docs.
- Real Consul/Vault/discovery read-back evidence before claiming runtime migration completion.

## Troubleshooting

- If new orders appear stuck, inspect `didar.SyncCursor` and `didar.OrderSyncHistory` for the latest processed Didar timestamp and compare it to fetched deal timestamps.
- If product/order outbox is idle, verify the durable initial product sync marker and latest successful initial `ProductSyncHistory`.
- If customer duplicates appear, inspect `OrderService` logs for CustomerService lookup failures immediately before customer creation.
- If centralized config does not load, verify `AddConfigLoaderExtension(...)` still runs before options binding and check provider path/prefix without logging secret values.

## Change Log

- 2026-06-02: Fixed Didar product write payloads by removing unsupported `Product.Fields`, routed Didar order dispatch through authenticated `OrderService` HTTP with deterministic `BasketId`, hardened the initial product sync marker against partial failed batches, verified Didar adapter tests with 18 tests and Didar infrastructure tests with 13 tests, and increased DidarSyncService to `0.1.12`.
- 2026-06-02: Normalized Didar product `UnitPrice` to an integer JSON number before save/update, preserved failed Didar write request/response payloads in product history, changed background order sync gating to require completed initial product sync history instead of only an active snapshot, verified Didar infrastructure tests with 19 tests and Didar service infrastructure tests with 13 tests, and increased DidarSyncService to `0.1.14`.
- 2026-06-02: Hardened Didar product lookup to accept only exact `Code`/`SKU`/`ProductCode` matches before update, preventing unrelated Didar search results from being updated with a different product code; verified Didar infrastructure tests with 21 tests and increased DidarSyncService to `0.1.15`.
- 2026-06-02: Fixed Sepidar product source parsing for direct array responses, added targeted test coverage, provisioned runtime endpoint/job/readiness keys in Consul, and increased DidarSyncService to `0.1.9`.
- 2026-06-02: Removed SepidarGateway dependency from the DidarSync Sepidar runtime path, added direct Sepidar session/header handling with `SepidarExtension`, changed direct product defaults to `api/Items`, added SKU lookup coverage without a gateway route, verified DidarSync infrastructure tests with 12 tests, and increased DidarSyncService to `0.1.10`; runtime remains blocked until direct Sepidar secrets are provisioned.
- 2026-06-02: Added WooSync provider regression coverage for the shared customer/provider failure semantics: `ProcessWooOrderAsync` now has a direct test proving `OrderService` provider failure is surfaced as retryable `ProviderUnavailable` after catalog verification succeeds.
- 2026-06-02: Re-ran local Phase 13 verification: Didar source/orchestrator tests passed with 17 tests, Didar infrastructure job/dispatcher tests passed with 10 tests, OrderService customer resolver tests passed with 2 tests, DidarSyncService and OrderService API builds passed, and documentation audit passed blocking checks. Runtime migration remains blocked until deployed discovery/health and smoke evidence exist.
- 2026-06-02: Implemented Problem 05 customer lookup failure semantics in `OrderService.HttpCustomerResolver` and the direct Didar Sepidar dispatcher; lookup misses can create customers, provider/create failures fail the order path for retry, and service/env versions increased to OrderService `1.2.14` and DidarSyncService `0.1.8`.
- 2026-06-01: Implemented Problem 04 status readiness safety by adding explicit non-production allow-all mode, production fail-fast validation, and no-filter/no-cursor-advance behavior; service version increased to 0.1.7.
- 2026-06-01: Advanced Problem 03 by wiring `ServiceDiscoveryExtension`, adding discovery-first Identity/Sepidar consumer config with fallback URLs preserved, provisioning the non-sensitive discovery consumer keys in Consul, and verifying Consul/Vault read-back with HTTP `200`; migration remains blocked because DidarSyncService has no passing Consul discovery check and the runtime health endpoint is not reachable.
- 2026-06-01: Completed Problem 02 test coverage for startup initial sync gates, durable initial marker skip, disabled Sepidar gate, invalid schedule validation, and scheduled daily runner execution.
- 2026-06-01: Implemented Problem 02 with `DidarInitialProductSyncJob`, `DidarProductSnapshotDailyHostedService`, and `IProductSnapshotSyncRunner`; service version increased to 0.1.4.
- 2026-06-01: Implemented Problem 01 by limiting Didar new-order fetches to remaining batch capacity before cursor advancement; added unit coverage and bumped service version to 0.1.3.
- 2026-05-31: Created draft corrective OpenSpec for sync correctness, WooSync parity, runtime migration, and shared customer failure handling.

## Ownership

- Owner: DidarSyncService / Platform Engineering.
- Cross-service owner for Problem 05: OrderService, because WooSync order creation flows through OrderService.
