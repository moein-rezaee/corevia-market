[فارسی](./market-payment-profile-mr-review-fix-merge-loop.fa.md) | [Roadmap](../roadmaps/services/market-payment-profile-delivery-roadmap.md)

# Phase 5 Report - Payment/Profile MR Review, Fix, and Merge Loop

## Scope
This report is the controlled Phase 5 evidence for 2026-06-18 and runtime feedback closure for 2026-06-19. The phase goal was to triage backend/frontend MR feedback, apply required fixes, rerun fresh validation, and prepare merge readiness. Commit/push and MR creation were performed with separate approval. No merge, deploy, publish, or Nexus mutation was performed. A limited Consul mutation for non-sensitive Order wallet top-up keys was performed with user approval and read back.

## Current CI Correction (2026-08-28)
- Market MR `!163` is the active Identity/MCP delivery MR. Pipeline `2640` failed before job scripts because its runner image referenced retired `192.0.2.2:8082` and the endpoint refused the connection.
- The correction moves CI job/service images, Docker defaults, Compose fallbacks, NuGet source, helper defaults, and Docker restore to the Corevia Bridge canonical paths: Docker `nexus.example.invalid:8083`, NuGet `nexus.example.invalid:8081`.
- Repository-stored Nexus credentials were removed. Build jobs now render an authenticated NuGet config from runtime variables and pass it only through a Docker BuildKit secret.
- The replacement pipeline must still be read back from the runner before this CI blocker is marked closed. This note does not authorize merge or deploy.

## Branch State
- Backend: `corevia-market`, branch `feature/market-payment-profile-roadmap`, upstream `origin/feature/market-payment-profile-roadmap`; worktree was clean before evidence updates.
- Frontend: `corevia-nikplus-ui`, branch `feature/nikplus-market-payment-profile-ui-roadmap`, upstream `origin/feature/nikplus-market-payment-profile-ui-roadmap`.

## MR Readback
- GitLab remotes:
  - backend: `http://gitlab.example.invalid/corevia/market.git`
  - frontend: `http://gitlab.example.invalid/corevia/nikplus-ui.git`
- After VPN activation, a temporary read-only GitLab API login session succeeded and the projects were read back:
  - backend project: `corevia/market`
  - frontend project: `corevia/nikplus-ui`
- Initial open MR queries for both branches returned `NO_OPEN_MR`.
- With separate approval, commits were pushed and MRs were created:
  - backend MR: `http://gitlab.example.invalid/corevia/market/-/merge_requests/46`
  - frontend MR: `http://gitlab.example.invalid/corevia/nikplus-ui/-/merge_requests/2`
- Readback after MR creation:
  - backend: `opened`, `mergeable`, no conflicts, blocking discussions resolved, pipeline `pending` (`http://gitlab.example.invalid/corevia/market/-/pipelines/646`)
  - frontend: `opened`, `mergeable`, no conflicts, blocking discussions resolved, pipeline `pending` (`http://gitlab.example.invalid/corevia/nikplus-ui/-/pipelines/647`)
- Readback after the runtime fix push:
  - backend: `opened`, `checking`, no conflicts, blocking discussions resolved, head pipeline `pending` (`http://gitlab.example.invalid/corevia/market/-/pipelines/649`)
  - frontend: `opened`, `mergeable`, no conflicts, blocking discussions resolved, head pipeline `pending` (`http://gitlab.example.invalid/corevia/nikplus-ui/-/pipelines/647`)
  - previous backend MR pipelines were canceled after the new push.
- User notes/reviewer feedback: none found at readback time.
- `glab` was not available in the current environment.
- Result: Phase 5 remains open until CI/MR checks pass and `SEC-CRED-001` is decided. Merge still requires separate approval.

## Local Fix Loop
- Scoped frontend lint initially failed for checkout/result/top-up/signup/profile/proxy files.
- `eslint --fix` was run only against frontend feature files.
- Limited manual fixes:
  - Removed an unnecessary `async` from the internal `fetchProfile` helper.
  - Removed unused imports, destructured values, and computed values in `pages/profile/index.vue`.
  - Added a local disable for the legacy `vue/no-multiple-template-root` rule on the Nuxt 3 profile page that legitimately uses `Teleport`.
- Frontend change scope: checkout/result/profile/customer routing feature files and payment/delivery/result components.

## Validation
- Backend:
  - Develop pipeline `702` confirmed the private NuGet source was reachable, then exposed two independent infrastructure defects: the read-only Runner Docker config bind rejected atomic credential replacement, and the IP compatibility proxy did not forward chunked Docker upload bodies. The proxy fix was verified with a real 1 MiB chunked registry upload (`POST=202`, `PATCH=202`); CI now uses a job-local Docker config path.
  - Develop pipeline `704` completed OTP package downloads but stalled during signed-package revocation checks. Process tracing showed repeated DNS waits for external Symantec CRL/OCSP hosts with no active Nexus connection; CI now selects NuGet offline revocation mode for the isolated runner while retaining signature validation.
  - Develop pipeline `706` proved the job-level revocation variable did not enter Docker build stages: OTP, Notification, and Gateway timed out in restore. All service Dockerfiles now set the build-stage mode explicitly; a no-cache OTP image build on the Runner host restored the API graph in 6.49 seconds. The same pipeline showed Sepidar's layers and manifest had already been published successfully, while retries of immutable tag `1.0.31` received a Nexus manifest `400`; backend pushes now verify matching existing content and reject only real immutable conflicts.
  - Develop pipeline `712` built all 12 images successfully but every manual deploy failed because Docker 29 on `srv-nikplus-155` used its containerd image store and forced HTTPS for private registry `192.0.2.2:8082` despite Engine insecure-registry metadata. The target now exposes containerd socket access to the authorized Docker operator group, and all deploys use authenticated plain-HTTP containerd pulls with the complete `corevia` namespace before Compose starts with local images only. Exact Sepidar compose image pull `1.0.32` passed from the target host.
  - `dotnet build shared/ConfigLoaderExtension/ConfigLoaderExtension.csproj /p:UseSharedCompilation=false /m:1` passed with 0 warnings.
  - `dotnet build OrderService/OrderService.Api/OrderService.Api.csproj /p:UseSharedCompilation=false /m:1` passed with 3 existing warnings.
  - `dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj /p:UseSharedCompilation=false /m:1` passed with 1 existing warning.
- Frontend:
  - Scoped lint passed after fixes:
    - checkout callback/result
    - profile/signup
    - payment result/top-up proxies
    - customer profile proxies
    - payment/delivery/result components
    - customer composable and routing helper
  - `npm run build` passed after fixes.
  - Existing npm `always-auth` config warnings and the `Toast.vue` chunking warning remain non-blocking for build.

## Security Review
- A limited scan still found raw credential references in existing frontend/backend helper scripts, CI, or old docs. The values are intentionally not repeated here.
- This remains a security blocker/required feedback item for MR delivery unless the owner explicitly scopes it out with a dated waiver and remediation owner.

## Runtime Config/Secret Review
- `ConfigLoaderExtension` no longer falls back to the `notification-service` prefix/path when `CONFIG_CENTER_PREFIX` or `SECRET_STORE_PATH` is omitted. In that case centralized providers are skipped and appsettings/env fallback remains authoritative.
- `ConfigLoaderExtension` was bumped to `1.1.2` for this runtime contract change, and its bilingual README/spec docs were updated.
- Bootstrap env keys `CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`, `VAULT_ADDR`, `VAULT_TOKEN`, and `SECRET_STORE_PATH` were not removed and remain part of the runtime contract.
- `ServiceDiscoveryExtension` remains discovery-first and preserves env/appsettings base URL fallback, so services can still launch standalone without Consul/Vault.
- Added `OrderService.Api/.env.example` to document provider bootstrap keys, fallback base URLs, and Vault-first key names.
- `OrderService.Api` runtime metadata was bumped to `1.2.11`, with service changelog entry `0.5.9`.
- Final Consul readback:
  - `nikplus/online-shop/prd/payment-service`: `key_count=50`, `missing=none`
  - `nikplus/online-shop/prd/order-service`: `key_count=112`, `missing=none`
- Final Vault readback, key inventory only:
  - `nikplus/online-shop/prd/payment-service`: `key_count=10`, `missing=none` for phase-required keys
  - `nikplus/online-shop/prd/order-service`: `key_count=7`, `missing=none` for phase-required keys
- No secret values were recorded in evidence.

## Database Initializer Review
- `PaymentService.Infrastructure.Postgres/DbInitializer.cs` does not use `EnsureCreatedAsync`. The current path creates the database when it is missing and then runs `MigrateAsync`; Payment did not lose ensure-create database behavior, it moved away from `EnsureCreated` to migration-based initialization.
- Related finding: `BasketService.Infrastructure.Postgres/DbInitializer.cs` still uses `EnsureCreatedAsync`; this was outside the Payment/Profile MR scope.

## Cache Extension Parity
- Market shared `CacheService` and Corevia Kit Cache both expose `TrySetAsync<T>`.
- Redis providers in both implementations use atomic `SET NX`/TTL semantics, and Memory providers preserve local/test parity.
- Market `CacheExtension` was bumped to `1.1.0`, and its README/changelog now record the new `TrySetAsync` API.
- Kit Cache counterparts were also synced on the same Kit branch: `Corevia.Kit.Cache.Abstractions`, `Core`, `Providers.Memory`, and `Providers.Redis` were all bumped to `1.1.0`, with bilingual README/changelog updates.
- The Kit counterpart for ConfigLoader was also synced in `corevia-kit`: branch `feature/kit-configloader-standalone-fallback`, commit `6e58d84`, package `Corevia.Kit.ConfigLoader.Core` version `1.0.1`. Kit push/MR still has a separate gate.

## Backend Deploy Health Gate
- On 2026-06-23, the 12 manual deploy jobs were confirmed to have no blocking post-rollout health/smoke check.
- A shared health gate was added to all 12 deploy jobs on the current branch without creating a new branch. After deployment, each job checks its service endpoint from the target host up to 18 times at five-second intervals and fails if the service remains unhealthy.
- Endpoint coverage: Identity `5270/health`, OTP `5254/health`, Notification `5260/health`, Customer `5265/health`, Catalog `5267/health`, Basket `5269/health`, Order `5271/health`, Invoice `5272/health`, Payment `5273/health`, Gateway `5280/health`, and SepidarGateway `5090/gateway/v1/api/Health`.
- YAML parsing, the 12-build/12-deploy/12-health-gate counts, and local governance validations were checked. No push, pipeline trigger, deploy, merge, or external-service mutation occurred in this step.

## Blockers
- `MR-CI-001` (Closed for backend MR): Pipeline 696 failed before script execution because of runner DNS. After reconciling the alias and verifying real image pulls, rerun jobs 6683, 6684, and 6685 all succeeded. By contract, the 12 builds run only on `develop` after merge. Historical frontend pipeline 647 still requires readback after backend deploy.
- `BUILD-NUGET-001`: Develop pipeline 700 could not reach the public `nuget-hosted` feed after the TLS fix. Source was changed to the private `nuget-group`; MR validation and a new develop build run remain required to close the blocker.
- `MR-MUTATION-001`: merge requires separate approval under the roadmap and was not performed in this phase. Frontend merge must wait until backend merge and successful deploy.
- `SEC-CRED-001`: Raw credentials in existing scripts/docs/CI must be remediated before merge or explicitly waived with owner/date.
- `DEPLOY-HEALTH-001`: The push portion is closed and the health gate is on the remote payment branch; GitLab validation and execution by the 12 real deploy jobs remain open.

## Merge Readiness
- Fresh local backend/frontend build/lint validation passed.
- Backend/frontend MRs are open and mergeable, with no user feedback recorded.
- Final merge readiness cannot be claimed yet because CI/MR checks are pending, merge approval is not present, and `SEC-CRED-001` remains open.
