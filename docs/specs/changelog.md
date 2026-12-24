[فارسی](./changelog.fa.md)

# Global Spec Changelog

## 0.6.58 (2026-10-05)
- Added a read-only Consul check for NikPlus Payment's SEP base URL and token path; any URL user info or query is masked.
- Bumped root package metadata to `1.0.61` for the diagnostic workflow update.

## 0.6.57 (2026-10-05)
- Fixed the Payment-container diagnostic's response capture so it can safely parse SEP status metadata without writing to the container filesystem.
- Bumped root package metadata to `1.0.60` for the diagnostic workflow update.

## 0.6.56 (2026-10-05)
- Refined the NikPlus SEP diagnostic to report sanitized JSON status/error metadata from the Payment-container request without revealing its token.
- Bumped root package metadata to `1.0.59` for the diagnostic workflow update.

## 0.6.55 (2026-10-05)
- Added an in-container curl probe and switched the temporary diagnostic image fallback to Docker Hub after the production host could not reach the private Nexus registry.
- Bumped root package metadata to `1.0.58` for the diagnostic workflow update.

## 0.6.54 (2026-10-05)
- Updated the NikPlus SEP diagnostic to enter Payment's network namespace with `nsenter` first, falling back to a temporary Docker image only if needed.
- Bumped root package metadata to `1.0.57` for the diagnostic workflow update.

## 0.6.53 (2026-10-05)
- Extended the manual NikPlus-only SEP diagnostic to compare the server's direct request with an HTTP/1.1 chunked request from Payment's network namespace; response bodies are discarded.
- Bumped root package metadata to `1.0.56` for the diagnostic workflow update.

## 0.6.52 (2026-10-04)
- Added a manual NikPlus-only SEP diagnostic that reports server disk availability, outbound route details, and a synthetic token response without showing secrets or opening the token. It does not restart Payment/Basket or confirm a payment.
- Bumped root package metadata to `1.0.55` for the CI diagnostic workflow.

## 0.6.51 (2026-10-04)
- Made the read-only NikPlus payment-log job runnable even when an unrelated build fails, and made documentation checks refresh stale target-branch refs reliably.
- Bumped root package metadata to `1.0.54` for the CI validation update.

## 0.6.50 (2026-10-04)
- Removed the cross-project Kit checkout that Market CI could not authorize. Market now carries the exact `Corevia.Kit.DatabaseConnection` source from Kit commit `43bb6b13063d69efa1305a8d6250e64540dd07f0`, with upstream provenance recorded in `corevia-kit/UPSTREAM.yml`, so Identity restore, validation, and image builds do not need a broader job-token allowlist. Deployment jobs remain manual.
- Bumped root package metadata to `1.0.53` for the CI dependency-source correction.

## 0.6.49 (2026-10-04)
- Added a manual, read-only Market CI job that collects payment-start failure lines from the NikPlus Payment and Basket containers, with common credentials and customer identifiers redacted. It does not restart services or run on Club.
- Added a pinned Corevia Kit source checkout for Identity validation and image builds, instead of relying on an undeclared sibling checkout. (Superseded by the tracked source copy in 0.6.50 after cross-project CI-token access was denied.)
- Bumped root package metadata to `1.0.52` alongside the CI workflow change.

## 0.6.48 (2026-10-04)
- The manual Market deployment now recreates the Nikplus Payment container when reusing the same pinned image, so it reloads startup-bound Consul/Vault configuration. Payment stays build-only in `corevia-payment`; deployment stays manual in Market, and Club is out of scope.
- Brought `main` up to date with the six documentation/operations files already on `develop` and bumped root metadata to `1.0.51`.

## 0.6.47 (2026-10-03)
- Updated Nikplus's Payment image pin to `1.0.56`, published by `corevia-payment`; the payment source repo now only validates/builds/publishes, while Market keeps the image delivery and manual deployment job.
- Removed the stale Market change-policy requirement for a local Payment `.csproj`, since application source/versioning now belongs to `corevia-payment`; bumped root metadata to `1.0.50`.

## 0.6.46 (2026-09-22)
- Removed `WooSyncService` entirely from this monorepo: deleted the source folder (`git rm -r WooSyncService`), the `docker-compose.yml` include block, the `woosync-service` M2M client and `woosync.read`/`woosync.write` scopes from `IdentityService`'s appsettings/seed data and specs (`contracts.md`, `acceptance.md`), the dead `woosync-service` entry from `scripts/docs/enforce-change-policy.sh`'s version-source gate list, the `woosync-service` row from `scripts/docker-build/README.md`/`.fa.md`, and stale `woosync.events` exchange defaults in `InvoiceService`/`CatalogService` example configs (normalized to the shared `onlineshop.events` convention). Updated root `README.md`/`.fa.md`, `shared/EventBus/README.md`, `docs/VAULT_CLEANUP_AUDIT.md`/`.fa.md` (dead links fixed following the same pattern used for RubikaBotService), and `docs/specs/acceptance.md`/`.fa.md`/`local-installer-package-publication.md`/`.fa.md` to drop stale WooSyncService references. `WooSyncService` was migrated to the `corevia-sync` repo as a Woo provider; no replacement is planned in this monorepo. `DidarSyncService` was left fully intact but is now explicitly marked deprecated (superseded by the Didar provider in `corevia-sync`) via banners in its `README.md`/`.fa.md`, `AGENTS.md`, and `docs/specs/README.md`/`.fa.md`; it will be removed from this monorepo in a later, separate cleanup.

## 0.6.45 (2026-09-21)
- Removed `RubikaBotService` and `shared/RubikaBot` entirely (Phase B1 of the [Market Decomposition Master Roadmap](../roadmaps/services/market-decomposition-master-roadmap.md)): deleted the source folders, the `.gitlab-ci.yml` build/deploy jobs and health-check case entry, the `Corevia.sln` project/configuration entries, the dead `docker-compose.yml` include comment, the `rubikabot-service` M2M client and `rubikabot.send` scope from `IdentityService`'s appsettings/seed data, the `rubikabot-service` entry from `.corevia/runtime-providers.yaml` and its validator manifest, the dead `COPY shared/RubikaBot/...` line from `WooSyncService`/`DidarSyncService` Dockerfiles, and the now-obsolete `scripts/catalog-cdc-test-insert/` smoke test (it validated the Catalog→RubikaBot flow specifically). Updated `overview.md`/`acceptance.md`/root `README.md` (both languages) to drop stale RubikaBotService references. No replacement service is planned in this monorepo.
- Removed `backups/SECRET_INVENTORY_README.md` from HEAD: it contained roughly 60 real, plaintext runtime secrets (Postgres/Redis/RabbitMQ/SQL Server passwords, the global `JWT_SECRET`, every service's M2M client secret, Consul/Vault tokens, Sep terminal credentials, WooCommerce API keys, VAPID keys, the Rubika bot token) committed since 2026-05-02. Every credential it listed must be treated as compromised and rotated; this change only removes it from HEAD, not from git history.

## 0.6.44 (2026-09-19)
- Retired the dead customer Nexus (`198.51.100.155`, formerly `srv-nikplus-155`, confirmed unreachable on ports 8081/8082/8083/8084) from active source defaults: `WooSyncService`/`DidarSyncService` `docker-compose.yml` and `Dockerfile` build-arg defaults, `scripts/docker-build/README.md`, `scripts/docker-deploy/README.md`, `scripts/nexus-image-retention/README.md`/`.fa.md`, and root `README.md` now default to the canonical `nexus.example.invalid:8083` (Docker) / `:8081` (NuGet, raw). `docs/specs/contracts.md`/`.fa.md` and `docs/specs/acceptance.md`/`.fa.md` updated to match, since they still declared the dead address as the canonical default.
- Removed several stale duplicate tables/sections left over from prior incomplete edits (root `README.md`'s "Image publishing" section and a malformed `daemon.json` example; `scripts/docker-build/README.md`'s Environment Variables table; `scripts/docker-deploy/README.md`'s Options/Environment Variables tables and an example output block) that had the old, dead defaults sitting directly above already-corrected duplicates.
- Corrected `docs/specs/contracts.md`/`.fa.md`'s "Root CI and local build defaults" NuGet line, which still named the wrong host *and* the wrong repository (`nuget-hosted`) — actual current `.gitlab-ci.yml` root `NUGET_SOURCE` is `http://192.0.2.2:8081/repository/nuget-group/index.json` per 0.6.43's hairpin-NAT fix (same-host loopback through the public hostname). `WooSyncService`/`DidarSyncService`'s own Dockerfile `NUGET_SOURCE` build-arg defaults are a separate, unaffected code path (they build via `scripts/docker-build/build.sh` with an explicit `--network host` argument, not the root `image:`-managed restore job that 0.6.43 fixed); pointing their fallback default at `nexus.example.invalid:8081` is still strictly an improvement over the confirmed-dead `198.51.100.155`, but it has not been pipeline-verified against the same same-host hairpin symptom and should be watched.
- Left Consul/Vault references to `198.51.100.155` (ports 8500/8200) and `DEPLOY_SERVER=198.51.100.155` untouched — that server remains live for those purposes; only its dead Nexus service was in scope. Historical/dated records (`docs/specs/changelog.md` itself, `docs/BASKET_1.0.11_DEPLOYMENT.md`, roadmap "Historical"/"superseded" entries, `docs/specs/market-payment-profile-delivery-readiness.md`/`.fa.md`'s explicitly-labeled retained evidence) were left as-is.
- `validate:change-policy` requires a version-source bump alongside any `WooSyncService`/`DidarSyncService` implementation change (their `Dockerfile`/`docker-compose.yml` count). Bumped `WooSyncService.Api/.env` `WOOSYNC_APP_VERSION` to `1.5.52` and `.csproj` `Version` to `1.5.57`, and `DidarSyncService.Api/.env` `DIDARSYNC_APP_VERSION` and `.csproj` `Version` to `0.1.29`.

## 0.6.43 (2026-09-18)
- Fixed a persistent, intermittent NuGet 401 (`NU1301`) on live/uncached package restores in CI, root-caused via the source-bridge's read-only `host-ssh.preflight` diagnostic against `platform-01`: the Nexus container actually runs on the same host as the only active `docker`-tagged GitLab runner (`corevia-platform-01-docker`, `192.0.2.2`), but `.gitlab-ci.yml`'s `NUGET_SOURCE` used the public hostname (`nexus.example.invalid`), which resolves to the VPN bastion (`192.0.2.1`) -- forcing every restore through an unnecessary hairpin NAT round-trip back to the same machine. Cached packages never showed the problem (no live round-trip needed); a genuinely uncached package always did. Changed `NUGET_SOURCE` to `http://192.0.2.2:8081/...`, the platform host's own private IP -- not `localhost`, which a first attempt used and which broke `validate:identity-mcp-runtime` (an `image:`-managed job with its own isolated network namespace, unlike the `docker build --network host` service-build jobs where `localhost` would have worked). `192.0.2.2` is reachable from both execution models.
- Confirmed via the runner inventory (`GET /runners`) that the only other `docker`-tagged runner is stale/inactive, so this does not risk misrouting a build that lands on a different host.
- Bumped repository package metadata to `1.0.49`.

## 0.6.42 (2026-09-17)
- Decommissioned local `PaymentService` application source in favor of the independent `corevia-payment` repo (DEC-018): `build:payment-service` now pulls and retags the image `corevia-payment`'s own CI publishes instead of building from local source.
- `PaymentService/PaymentService.Api/.env`'s `PAYMENT_APP_VERSION` now names the `corevia-payment` image tag to pull, not a locally-built version; set to `1.0.14`, a tag `corevia-payment` has actually published.
- Bumped repository package metadata to `1.0.48`.

## 0.6.41 (2026-07-24)
- Kept installer template synchronization independent from service artifact publication: `.env.example` and `appsettings.example.json` changes no longer count as binary service implementation changes.
- Added the missing WooSyncService and DidarSyncService version-source gates so implementation changes must update both the real `.env` service version and the service `.csproj`.
- Moved the blocking example validator from public `ruby:3.3-alpine` plus runtime `apk add` to the prebuilt internal Corevia CI image.
- Bumped root project metadata to `1.0.7` for the repository-level release-policy correction.

## 0.6.29 (2026-09-03)
- Updated the Identity and OTP build/deploy rules to run when the CI configuration changes, ensuring merged OTP runtime fixes are delivered to server 155 instead of remaining only in source.
- Bumped repository package metadata to `1.0.46`.

## 0.6.28 (2026-09-03)
- Routed backend CI SSH delivery to the reachable NetBird address of server 155 (`192.0.2.7`) instead of the public address that timed out from the platform runner.
- Kept public service endpoints unchanged; this change only fixes the runner-to-deploy-host path.
- Bumped repository package metadata to `1.0.45`.

## 0.6.27 (2026-09-03)
- Updated backend CI to stream each built image directly to the deployment host instead of uploading large image archives to GitLab artifacts.
- Kept the canonical Nexus registry for image build and publish while avoiding the production host's unreliable server-side Nexus Docker connection.
- Bumped repository package metadata to `1.0.44`.

## 0.6.26 (2026-09-03)
- Changed backend deploy jobs to transfer the exact image built by the matching build job as a short-lived artifact and load it on server 155 before Compose starts.
- Removed the production deploy dependency on server-side access to the Nexus Docker endpoint; build and publish continue to use `nexus.example.invalid:8083`, while NuGet continues to use `nexus.example.invalid:8081`.
- Bumped repository package metadata to `1.0.43`.

## 0.6.25 (2026-08-28)
- Reconciled Market CI job/service images, Docker build/publish/deploy defaults, Compose/Dockerfile fallbacks, and NuGet sources with the canonical Nexus paths: Docker `nexus.example.invalid:8083` and NuGet `nexus.example.invalid:8081`.
- Removed active references to retired `192.0.2.2:8082`, `198.51.100.155:8082`, and `18882` compatibility paths from the Market delivery path.
- Replaced repository-stored Nexus credentials with runtime-only inputs and an ephemeral Docker BuildKit NuGet secret.
- Bumped repository metadata to `1.0.38` and incremented the matching service `.env`/`.csproj` version sources required by repository governance.

## 0.6.24 (2026-08-05)
- Bounded every backend container's Docker JSON logs to five 20 MiB files.
- Reduced noisy framework, Entity Framework, HTTP client, and Ocelot categories to Warning in Production while preserving application Information events.
- Moved reconstructed Sepidar downstream curl diagnostics to Debug; authorization masking remains mandatory.
- Bumped repository metadata to `1.0.37` and all backend runtime versions so deployment recreates every affected container with the new logging policy.

## 0.6.23 (2026-07-28)
- Updated documentation audit policy to ignore intentional operational backup artifacts and unresolved cross-repository placeholder links.
- Added the CatalogService temporary minimum-stock visibility configuration and Consul-backed storefront filtering.

## 0.6.22 (2026-07-27)
- Updated backend Docker build jobs to use host networking so NuGet restore can reach the private Nexus endpoint from inside the build container.
- Bumped repository package metadata to `1.0.36`.

## 0.6.21 (2026-07-22)
- Corrected every GitLab CI job and service image reference to use the reachable private Nexus registry endpoint (`192.0.2.2:8082`). The previous `nexus.example.invalid` hostname timed out from the platform runner before jobs could start.
- Bumped repository package metadata to `1.0.35`.

## 0.6.19 (2026-07-11)
- Added CI/CD persistence and environment-derived Consul synchronization for NotificationService push subscriptions.
- Bumped repository package metadata to `1.0.33`.

## 0.6.17 (2026-05-25)
- Repointed backend Docker pull defaults from the retired Nexus domain to the direct Nexus Docker group connector `198.51.100.155:8084`.
- Repointed NuGet restore defaults from the retired Nexus domain and slow `nuget-group` proxy path to the hosted cache endpoint `http://198.51.100.155:8081/repository/nuget-hosted/index.json`.
- Repointed Docker push/script defaults from the old registry host to the Nexus hosted connector `198.51.100.155:8082`.
- Standardized Dockerfiles to keep `--allow-insecure-connections` when overriding the HTTP Nexus source during Docker builds.
- Standardized backend Docker restore layers so only solution/global metadata and project files are copied before `dotnet restore`, preserving NuGet cache across normal source edits.
- Aligned remaining backend Dockerfiles and compose build args on `DOCKER_REGISTRY=198.51.100.155:8084` for Nexus base image pulls.
- Added RubikaBotService and WooSyncService to the repository Docker build tool service list so all backend service images are covered by bulk builds.
- Added `global.json` to pin local builds to the installed .NET 9 SDK so normal restores do not use .NET 10 and request missing net9 runtime packs from Nexus.
- Bumped root project metadata to `1.0.6` for the repository-level build/deployment registry change.

## 0.6.16 (2026-05-22)
- Corrected backend Dockerfile, compose, and docs-site Nexus registry defaults to use Docker-compatible image references without the `https://` URL scheme for the then-current Nexus Docker path.
- Standardized root CI NuGet restore back to the Nexus NuGet group endpoint and made backend Dockerfiles apply the `NUGET_SOURCE` build argument before restore.
- Bumped root project metadata to `1.0.5` for the repository-level build/deployment configuration change.

## 0.6.15 (2026-05-03)
- Updated all root backend deploy SSH/SCP targets in `.gitlab-ci.yml` to use `DEPLOY_SSH_USER` (default `leader`) instead of `DEPLOY_USER`, preventing overridden CI variables from forcing the wrong SSH account and breaking deploy preflight authentication.
- Hardened `deploy:order-service` and `deploy:basket-service` with a Vault preflight that verifies `JWT_SECRET` exists and is readable at each service secret path before restart, so deploy fails fast with an explicit secrets-path error instead of starting unhealthy containers.
- Fixed false-negative Vault preflight resolution on deploy host by adding a fallback from `VAULT_ADDR=http://vault:8200` to `http://127.0.0.1:8200` when hostname `vault` is not resolvable outside container DNS.
- Standardized Vault token source selection for order/basket deploy preflight to `ONLINE_SHOP_VAULT_TOKEN` (with fallback to `VAULT_TOKEN`) to avoid collisions with stale group-level `VAULT_TOKEN` values.
- Updated `MessagingExtension` startup behavior to be non-blocking when `RABBITMQ_HOST` is not configured, so services can boot without RabbitMQ and rely on EventBus in-memory fallback instead of crashing during DI registration.

## 0.6.14 (2026-05-03)
- Hardened all root backend `deploy:*` jobs in `.gitlab-ci.yml` to fail fast when Nexus registry login does not succeed after three retries, instead of continuing to `docker compose pull` with an ambiguous downstream failure.
- Kept explicit retry logging per attempt and added a terminal error message (`Nexus registry login failed after 3 attempts`) so stage-deploy failures are directly attributable to registry authentication/connectivity issues.
- Updated backend service `docker-compose.yml` and service API `Dockerfile` registry defaults from retired `198.51.100.155` to live `198.51.100.155` so runtime/build fallback paths cannot silently target the old Nexus host.

## 0.6.13 (2026-04-30)
- Hardened root backend deploy SSH bootstrap in `.gitlab-ci.yml` so `SSH_PRIVATE_KEY` now supports both GitLab file-type variables (path input) and masked/plain variables (raw key content) without producing invalid key material.
- Added a mandatory SSH authentication preflight (`BatchMode`) in root deploy jobs before the first `scp` step so invalid key/user combinations fail fast with an explicit auth failure point instead of failing later during file sync.
- Added a root CI default `DEPLOY_USER=leader` to align SSH deploy jobs with the production server login account and prevent implicit fallback to `ubuntu` when project/group variables are unset.

## 0.6.12 (2026-04-29)
- Hardened root `deploy:order-service` and `deploy:invoice-service` jobs to persist the live `REGISTRY` value into the remote service `.env` files before `docker compose pull`, preventing compose-level fallback to the retired registry host during manual deploy reruns.

## 0.6.11 (2026-04-29)
- Repointed every root backend GitLab deploy image, Docker-in-Docker insecure-registry hint, and production environment URL from the retired `198.51.100.155` host to the live `198.51.100.155` infrastructure endpoint so direct `develop` pipelines can build and deploy against reachable Nexus/SSH targets again.

## 0.6.11 (2026-07-07)
- Reconciled NIK Plus customer profile and checkout notification data freshness after online payment: CustomerService now maps Sepidar email, and PaymentService SMS balance selection skips placeholder zero values.

## 0.6.10 (2026-04-28)
- Repointed the root application CI registry variable to the live GitLab/Nexus host so shell-executed build jobs stop dialing the stale registry endpoint during direct `develop` pipelines.
- Repointed the shared root `NuGet.config` and root `NUGET_SOURCE` CI variable to the live Nexus host so backend Docker builds restore .NET packages from a reachable feed.

## 0.6.9 (2026-04-28)
- Temporarily removed root documentation site validation/deployment jobs from GitLab CI while keeping documentation source governance checks.
- Removed the unused root `docs` stage from the main pipeline stage list during the suspension.

## 0.6.8 (2026-04-24)
- Hardened the root documentation site validation job to generate an explicit Nexus `.npmrc`, enforce global `always-auth`, and fall back from `npm ci` to `npm install` when the root lockfile is temporarily out of sync, so direct `develop` pipelines no longer fail the docs stage before impacted service builds can run.
- Kept root docs validation blocking on merge requests but made it non-blocking on direct `develop` pushes so backend service image builds can continue when the docs dependency mirror lags behind.

## 0.6.7 (2026-04-24)
- Updated the root GitLab build rules so direct `develop` pushes that modify repository workflow files (`.gitlab-ci.yml` / `.gitlab-ci-docs.yml`) can re-trigger the impacted `order-service` and `invoice-service` build jobs, allowing fresh images after CI-rule fixes.

## 0.6.6 (2026-04-23)
- Fixed the root GitLab docs pipeline contract so `deploy:documentation site-main` is filtered by the same docs-input `changes` rules as `validate:documentation site-build-main`, preventing direct `develop` pushes from failing pipeline creation on a missing `needs` dependency.
- Clarified the global CI contract: backend-only pushes to `develop` must still create a valid pipeline, while root docs redeploy remains automatic only when root docs inputs changed.

## 0.6.6 (2026-10-05)
- Added a manual NikPlus Payment diagnostic that compares the live service's .NET `HttpClient` SEP token request with a safe network-level probe, using the effective runtime URL/path and removing the temporary probe files afterward.

## 0.6.5 (2026-04-22)
- Hardened the root documentation site bundler shim so docs builds can resolve hoisted or local `node_modules` layouts without failing the pipeline.
- Declared the root docs `deploy` stage explicitly in the docs CI include so automatic redeploy jobs remain schedulable after `develop` merges.
- Added deploy-time HTTP retry logic for the root docs site so transient container warm-up does not fail otherwise healthy deployments.
- Routed the root docs validation job through the internal Nexus npm registry so CI no longer stalls on direct external package resolution.
- Pinned root documentation site dependencies to exact `3.7.0` so Nexus-hosted packages and CI/server installs resolve the same release deterministically.
- Restricted the root `validate:change-policy` job to merge requests so post-merge `develop` docs redeploy pipelines are not blocked by branch-wide governance diffs.

## 0.6.4 (2026-04-22)
- Added a dedicated deployable `docs-site/` artifact for the root repository and standardized the public route to `http://198.51.100.155:4301`.
- Added automatic `develop`-branch deployment of the root documentation site site through GitLab CI + SSH sync + container rebuild on the production server.

## 0.6.3 (2026-04-22)
- Reduced merge request pre-build duration by running the root documentation site validation only when documentation/site inputs change.
- Kept repository-level governance explicit: CI workflow changes still require a repository version bump and synchronized global specs updates.

## 0.6.2 (2026-04-18)
- Enabled explicit `merge_request_event` governance as part of the repository CI contract so MR validation no longer depends on push pipelines for feature branches.
- Standardized a mandatory pre-build governance gate that fails CI when required version bumps, docs updates, or specs updates are missing.
- Tightened version-governance wording to require changed services to bump both their real `.env` version key and owning `*.csproj`, and changed shared extensions to bump their owning `*.csproj`.
- Corrected the CI ownership boundary: root governance covers only the monorepo source, while `infrastructure/` and `../corevia-nikplus-ui/` keep separate CI/CD flows.

## 0.6.1 (2026-04-13)
- Added the canonical Consul service discovery naming contract: `Service.ID = nikplus-prd-online-shop-<service-name>-<port>`.
- Standardized HTTP health `CheckID` to the Consul-derived form `service:<Service.ID>` for online-shop runtime registrations.
- Added an explicit runtime migration rule that `ServiceDiscovery:Services:*` consumer keys must be provisioned and verified in Consul app-config, not left only in local `appsettings.json`.

## 0.6.0 (2026-04-12)
- Added strict documentation governance automation: staged/CI change-policy checks now enforce version bump + docs update + spec update based on changed backend, infrastructure, and frontend areas.
- Added automatic docs metadata update workflow for staged markdown files in pre-commit hooks.
- Standardized documentation site validation as three independent documentation instances (main, infrastructure, frontend) in CI build gates.

## 0.5.0 (2026-04-09)
- Added mandatory centralized runtime migration workflow: local audit, cleanup, classification, provider readability verification, `IConfiguration` injection verification, service discovery verification, and final local file cleanup.
- Added explicit no-silent-error contract for `ConfigCenterExtension`, `SecretStoreExtension`, `ConfigLoaderExtension`, and service startup/bootstrap code.
- Standardized requirement to use shared `Logging` and `ErrorHandling` for centralized runtime bootstrap failures.

## 0.4.0 (2026-04-08)
- Added mandatory runtime config/secret/discovery governance contract for all services.
- Standardized service startup rule: `AddConfigLoaderExtension(...)` executes before options binding.
- Standardized Consul naming contract (kebab-case paths) to `IConfiguration` PascalCase section mapping.
- Added shared Rubika bot extension governance notes to overview/contracts/acceptance baseline.

## 0.3.1 (2026-04-05)

- Standardized service compose files to consume shared Docker networks (`gateway`, `services`, `data`, `messaging`) as `external: true`.
- Prevented deployment failures caused by pre-existing server networks that are not compose-labeled.

## 0.3.0 (2026-02-17)

- Reworked specs to service-logic aware baseline.
- Unified monorepo/spec governance wording with architecture and version policies.

## 0.2.0 (2026-02-17)

- Completed monorepo-wide baseline specs (`overview`, `contracts`, `acceptance`).

## 0.1.0

- Initial global spec baseline.
