[فارسی](./acceptance.fa.md)

# CustomerService Runtime Migration Acceptance

## Existing Real Customer

- Given a real customer already matches by national ID, phone, email, or exact first-name/last-name
- When `POST /v1/api/RealCustomer` is called
- Then the existing customer ID is returned and no new Sepidar ID is allocated.

- Given no customer matches
- When a real customer is created
- Then the supplied `phoneNumber` is persisted and all IDs are obtained through `FMK.spGetNextId`.

- Given a detail-ledger title already exists in `ACC.DL`
- When a real customer is created with the same first-name/last-name
- Then the existing `DLId` is reused and no duplicate `ACC.DL` row is inserted.

## Scenario 1: Local Audit And Cleanup

- Given: local runtime files (`appsettings.json`, real `.env`, `docker-compose.yml`, `Program.cs`, option classes) are inventoried.
- When: unused/duplicate keys and local secret/runtime keys are removed from `.env`.
- Then: local `.env` keeps only bootstrap/provider and app-version keys, and no hardcoded runtime secrets remain.

## Scenario 2: Centralized Config And Secrets

- Given: service-specific Consul prefix and Vault path are identified.
- When: non-sensitive config is provisioned in Consul and secrets are provisioned in Vault with naming contracts.
- Then: runtime reads merged values via `AddConfigLoaderExtension(...)` and configuration consumers resolve values from `IConfiguration`.

## Scenario 3: Discovery And Bootstrap

- Given: service discovery metadata is defined for `customer-service`.
- When: Consul service registration/health checks are provisioned operationally (outside service app-config keys) and deploy pipeline derives `.../customer-service` suffix from shared CI variables.
- Then: service registers as healthy via `/health` and deploy flow preserves centralized runtime contract.

## Scenario 4: Sepidar Endpoint Resolution

- Given: Consul discovery has a healthy registration with standardized name format `nikplus-prd-online-shop-node-port` (for Sepidar: `nikplus-prd-online-shop-sepidar-gateway-5090`).
- When: `SepidarClient` is created.
- Then: Sepidar base address is resolved from discovery using centrally-managed `ServiceDiscovery:Services:Sepidar:ServiceName` / `ServiceDiscovery:Services:Sepidar:ServiceNames` and not hardcoded.

## Scenario 5: Discovery Fallback For Upstream Dependencies

- Given: `ServiceDiscovery:Services:Sepidar` and `ServiceDiscovery:Services:Identity` are configured and compatibility environment URL keys exist.
- When: discovery provider is unavailable or returns no healthy endpoints.
- Then: CustomerService falls back to `SEPIDAR_BASE_URL` and `IDENTITY_BASE_URL`/`ServiceAuth:IdentityBaseUrl` from environment-loaded `IConfiguration`.

## Scenario 5: Identity Endpoint Resolution For ServiceAuth

- Given: Consul discovery has a healthy registration with standardized name format `nikplus-prd-online-shop-node-port` (for Identity: `nikplus-prd-online-shop-identity-service-5270`).
- When: ServiceAuth token/introspection flow runs.
- Then: Identity endpoint is resolved from `ServiceDiscovery:Services:Identity:ServiceName` / `ServiceDiscovery:Services:Identity:ServiceNames`.

## Scenario 6: Phone Lookup Digit Normalization

- Given: a customer phone exists in upstream data and input may contain ASCII, Persian, or Arabic-Indic digits.
- When: `GET /v1/api/Customer/ByPhone/{phoneNumber}` is called.
- Then: lookup normalizes phone variants and returns the same customer regardless of prefix, formatting, or digit script.

## Scenario 7: Checkout-Safe Phone Lookup Fast Path
- Given: Basket checkout calls `GET /v1/api/Customer/ByPhone/{phoneNumber}` without `fresh=true` and the customer exists in the cached customer list.
- When: SepidarGateway full customer hydration is slow, unavailable, or would exceed the caller timeout.
- Then: CustomerService returns the cached customer and does not call `GET /v1/api/Customers/{CustomerID}` on the default path.

## Scenario 8: Explicit Fresh Phone Lookup
- Given: a caller explicitly sends `fresh=true` for `GET /v1/api/Customer/ByPhone/{phoneNumber}`.
- When: the cached customer is found and lacks a balance (`AccountingRemainder`).
- Then: CustomerService attempts a targeted, time-budgeted (currently 4s) hydration of only that customer, falling back to the cached customer if hydration fails or exceeds the budget.

## Scenario 8b: Fresh Lookup Never Re-Pulls the Full Customer List
- Given: any caller sends `fresh=true` for `GET /v1/api/Customer/ByPhone/{phoneNumber}` or `GET /v1/api/Me/Customer` (which defaults to `fresh=true`).
- When: CustomerService serves the request.
- Then: it must not call `SepidarDataCache.RefreshCustomersAsync()` (a full, unbounded re-pull of Sepidar's entire customer list) as part of serving that single-customer request. A regression here shipped to production and turned every profile-page load into a multi-minute stall before being fixed; see `changelog.md` `1.0.23`.

## Scenario 9: Fresh Authenticated Profile Read
- Given: an authenticated profile read (`GET /v1/api/Me/Customer`, default `fresh=true`) follows a successful wallet top-up or online payment, or is simply the first profile load after login.
- When: the request is served.
- Then: CustomerService returns the customer's real name and account-balance fields within the bounded hydration budget (a few seconds), not a stale placeholder and not a multi-minute wait.

## Scenario 10: Profile Edit Cache Miss Fallback
- Given: profile edit resolved a valid Sepidar customer business id by the verified phone, but the CustomerService cached list has not caught up.
- When: the update handler reads that customer by id before saving changes.
- Then: CustomerService attempts direct full-customer hydration from Sepidar before returning not found.

## Scenario 11: Administrative Division Business Id Normalization
- Given: Sepidar returns country, province, or city data with raw numeric provider ids in the administrative division cache.
- When: CustomerService reads or refreshes administrative divisions for profile or basket address flows.
- Then: returned country, province, city, and parent references are normalized to CustomerService business ids before consumers receive them.

## Scenario 7: RealCustomer Create Authorization

- Given: a service token with `customer.write` scope.
- When: `POST /v1/api/RealCustomer` is called.
- Then: the request succeeds with `201` and returns `{ id }`.

## Negative Scenarios

- Missing required config:
  - Bootstrap logs explicit warning and falls back to local defaults; migration validation remains failed until centralized config is fixed.
- Missing required secret:
  - Bootstrap logs explicit warning and falls back to local defaults; migration validation remains failed until secret is restored.
- Provider `401/403`:
  - Bootstrap logs provider access failure and fallback activation without leaking secret values.
- Invalid path/mount/prefix:
  - Bootstrap logs failing prefix/path and keeps service operational through local fallback.
- Discovery registration failure:
  - Runtime validation gate fails and deployment is not considered migration-complete.
- Bootstrap order violation:
  - Any options binding before `AddConfigLoaderExtension(...)` is non-compliant and must be corrected.

## Observability

- Required logs from shared `Logging`:
  - centralized config fallback activation warning
  - secret store fallback activation warning
  - startup/service request logs and health checks
- Required error shape/exception path from shared `ErrorHandling`:
  - service/business failures remain surfaced through shared ProblemDetails pipeline.
- Required operator-facing human-readable messages:
  - concise provider/prefix/path failure diagnostics without secret leakage.

## Final Review Gate

- Local files cleaned after migration: yes.
- Real runtime tokens/credentials validated: required at rollout.
- `IConfiguration` injection validated: required at rollout.
- At least one config/secret-dependent endpoint passes smoke test: required at rollout.
- Discovery registration and health endpoint validated: required at rollout.

<!-- CHANGE_GOVERNANCE_SPEC_2026_02_17 -->

## Change Governance Requirements

- Version bump evaluation is required for every change.
- If runtime/deployment behavior changes, update main environment version keys and project version metadata when applicable.
- Spec and implementation must be updated together when contracts/behavior/validation/error handling change.
- Implementation quality must preserve:
  - Clean Code
  - Clean Architecture boundaries
  - CQRS + Vertical Slice compatibility
