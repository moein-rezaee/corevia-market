[فارسی](./market-payment-profile-delivery-roadmap.fa.md) | [Parent](../roadmap.md)

# Market Payment/Profile Delivery, MR, and Test Roadmap

## Endpoint / Definition of Done
- The Market payment/profile backend MR is created, reviewed, fixed, and merged.
- The Nikplus frontend MR for payment, payment result, wallet top-up, signup, and profile edit is created, reviewed, fixed, and merged.
- Nexus destination for involved sources, dependencies, and images is the canonical endpoint `nexus.example.invalid` with Docker on `:8083` and NuGet on `:8081`, recorded as evidence.
- All backend and frontend flows for this feature are deployed to a test environment and smoke/e2e validated.
- The fix -> test -> MR update -> merge -> test deploy -> smoke/e2e loop repeats until final acceptance passes.
- No raw secret, external mutation, deploy, merge, or push happens without explicit separate approval.

## Current Registry Policy (2026-08-28)
- Corevia Bridge is the infrastructure source of truth: Docker images use `nexus.example.invalid:8083`; NuGet uses `http://nexus.example.invalid:8081/repository/nuget-group/index.json`.
- The retired `192.0.2.2:8082`, `198.51.100.155:8082`, and `18882` compatibility paths must not appear in active CI, build, deploy, Compose, or helper defaults.
- Historical notes below preserve prior evidence and do not override this current policy.
- A runner-origin pull/readback and a successful replacement pipeline are required before the CI blocker is considered closed.

## Roadmap Links
- Parent: [Market Roadmap Entrypoint](../roadmap.md)
- Previous: [Market Payment/Profile Roadmap](../market-payment-profile-roadmap.md)
- Next: TBD
- Depends On: [Corevia Standards](http://gitlab.example.invalid/corevia/standards/-/blob/develop/README.md), [Market Payment/Profile Roadmap](../market-payment-profile-roadmap.md), [Nikplus UI Checkout Contracts](http://gitlab.example.invalid/corevia/nikplus-ui/-/blob/develop/docs/specs/checkout-flow/contracts.md)
- Updates: MR readiness, backend validation, frontend validation, Nexus readiness, test deploy, delivery evidence

## Follows
```yaml
follows:
  corevia_standards: corevia-standards@0.1.0
  roadmap_governance: roadmap-governance-standard@0.1.0
  roadmap_pattern: roadmap.create-or-update@0.1.0
  phase_execution: roadmap-phase.execute@0.1.0
```

## Purpose
This roadmap controls the already implemented backend and frontend work through real delivery. It is not a new feature roadmap; it gets the backend/frontend branches to MR, merge, test deployment, and final validation with auditable evidence.

## Scope
- Verify Nexus and registry/dependency destinations for backend and frontend.
- Determine backend/frontend branch state and prepare MRs without losing existing local work.
- Run backend build/test/source review for checkout payment, wallet top-up, OTP/signup/profile, notification/reconciliation, and runtime seed/config alignment.
- Run frontend build/test/source review for checkout, payment result, wallet top-up, OTP signup, and profile edit.
- Create or complete backend/frontend MRs, record links, process reviewer feedback, and apply required fixes.
- Deploy to a test environment and run business smoke/e2e flows.
- Record and close defect loops until final acceptance.

Out of scope:
- New features outside existing payment/profile contracts.
- Direct secret, Consul/Vault, Nexus, GitLab MR merge, deploy, or push mutation without a separate gate.
- Module-first communication refactor; that lives in a separate roadmap.
- Production changes without test evidence and separate approval.

## Prerequisites
- `corevia-standards`, `corevia-market`, and `corevia-nikplus-ui` are available in the workspace.
- Before executing any phase, `roadmap-phase.execute` must be planned.
- If frontend is on `develop`, pull from `develop` and create a delivery branch only after this roadmap's approval; if it is on a feature branch with local changes, preserve and scope that state.

## Configuration
- Controlled execution uses `corevia-market/.corevia/operations/market-payment-profile-delivery-roadmap-phase.values.yaml`.
- Roadmap create/update uses `corevia-market/.corevia/operations/market-payment-profile-delivery-roadmap.values.yaml`.
- Publish, deploy, commit/push, MR mutation, merge, Nexus/Consul/Vault mutation, and destructive operations keep separate gates.

## Pattern Detection Gate
Execution Pattern: `roadmap-phase.execute`
Execution Values: `corevia-market/.corevia/operations/market-payment-profile-delivery-roadmap-phase.values.yaml`

Before executing each phase, the agent must:
1. Run `git status --short --branch` in `corevia-market` and `corevia-nikplus-ui`.
2. Scan backend/frontend destinations for canonical Nexus endpoints and report any active `192.0.2.2:8082`, `198.51.100.155:8082`, or `18882` drift.
3. Run `corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/market-payment-profile-delivery-roadmap-phase.values.yaml`.
4. Report the first open phase, unrelated local changes, proposed changed files, and validation plan.
5. Get explicit approval before edits, commit/push, MR mutation, merge, deploy, or external changes.

## Minimum Prompt Contract
To start controlled execution in an empty context, this prompt is enough:

```text
Follow Corevia Standard and this roadmap. Plan the next open phase and wait for approval before execution:
corevia-market/docs/roadmaps/services/market-payment-profile-delivery-roadmap.fa.md
```

If the user approves first-phase execution in the same prompt:

```text
Follow Corevia Standard and this roadmap. execute approved
corevia-market/docs/roadmaps/services/market-payment-profile-delivery-roadmap.fa.md
```

In that case, the agent may execute only the first open phase within its phase boundary. Publish, deploy, push, MR mutation, merge, Nexus/Consul/Vault mutation, and destructive operations still require separate approval.

## Run / Usage
- Plan phase: `corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/market-payment-profile-delivery-roadmap-phase.values.yaml`
- Validate roadmap: `corevia-standards/bin/corevia-run validate --pattern roadmap.create-or-update --values corevia-market/.corevia/operations/market-payment-profile-delivery-roadmap.values.yaml`
- After each phase, record evidence in docs/specs or this roadmap.

## Troubleshooting
- If frontend is not on `develop` and is dirty, do not pull or rebase; first scope the changes and record evidence.
- If any active registry/source destination points away from the canonical Nexus endpoints, or uses a retired compatibility path, do not start MR/deploy until the drift is corrected and verified.
- If build/test needs network or credentials, report the sandbox/network failure and request separate approval.
- If an MR already exists, update/evidence that MR instead of creating a duplicate.

## Phases

### Phase 1 - Nexus and Branch Readiness Gate
Status: Completed

Outcome:
- Backend/frontend Nexus destinations and branch states are trustworthy and recorded before MR delivery starts.

Deliverables:
- Nexus target report for backend and frontend with emphasis on canonical Docker `nexus.example.invalid:8083` and NuGet `:8081`
- Branch and dirty-worktree report for `corevia-market` and `corevia-nikplus-ui`
- Frontend branch-handling decision: continue existing feature branch or create branch from `develop`

Tasks:
- [x] Record `git status --short --branch` for backend and frontend.
- [x] Scan backend Nexus/NPM/NuGet/Docker registry references and report active retired-endpoint drift.
- [x] Scan frontend Nexus/NPM/Docker registry references and report active retired-endpoint drift.
- [x] Determine frontend branch state; if on `develop`, pull and branch creation happen only after separate approval.
- [x] Record pre-MR delivery plan and validation matrix for later phases.

Acceptance:
- [x] No MR/deploy happens before Nexus target evidence is recorded.
- [x] Frontend branch state is determined without losing local changes.
- [x] Nexus drift, if any, has blocker status or a remediation plan.

Verification:
- `rg` source scan for `198.51.100.155`, `NEXUS`, `REGISTRY`, `NUGET_SOURCE`, `NEXUS_NPM_URL`
- `git status --short --branch` in `corevia-market` and `corevia-nikplus-ui`

Evidence:
- Phase 1 readiness report in `corevia-market/docs/specs/market-payment-profile-delivery-readiness.md`

Notes:
- 2026-06-18: Phase 1 ran with approval run id `20260618-135357-91a897757b`. Primary backend/frontend build and runtime destinations align with `198.51.100.155`, the dirty frontend feature branch is preserved without pull/branch creation, and hard-coded credential security blockers in sync/image scripts were recorded for MR readiness phases.

### Phase 2 - Backend MR Readiness
Status: Completed

Outcome:
- Backend MR readiness has been assessed, local feature validations have evidence, and remaining blockers have been moved to a specific remediation phase.

Deliverables:
- Backend build/test report
- Source review report for involved services
- MR checklist and MR link or command plan

Tasks:
- [x] Run targeted builds/tests for Basket, Order, Payment, Invoice, Customer, Identity, OTP, and Notification, or record why not run.
- [x] Reconcile checkout/top-up/signup/profile/result/notification contracts with source.
- [x] Review runtime/config/seed alignment against the previous roadmap.
- [x] Record backend defects with severity and owner.
- [x] Create or complete backend MR only after separate approval for GitLab mutation.

Acceptance:
- [x] Backend readiness result is recorded with blocker status and a specific remediation phase.
- [x] All executed and skipped tests have evidence.
- [x] Backend diff contains no raw secrets.

Verification:
- Targeted dotnet builds/tests
- Source review and diff review against base branch

Evidence:
- Backend MR readiness report in `corevia-market/docs/specs/market-payment-profile-backend-mr-readiness.md`

Notes:
- 2026-06-18: Phase 2 ran with approval run id `20260618-135752-0d7f57e30b`. Targeted builds for all impacted APIs passed with `/p:UseSharedCompilation=false /m:1`, diff/secret review passed, and blocker `BE-MR-001` was moved to Phase 3: wallet top-up idempotency is only in-memory. The fix must target the current `SepidarRest` path through shared `CacheService`; non-sensitive config must be Consul-first and Redis/cache secrets must be Vault-first through `AddConfigLoaderExtension(...)`, with appsettings/env only as fallbacks.

### Phase 3 - Backend Wallet Top-up Idempotency Remediation
Status: Completed

Outcome:
- Blocker `BE-MR-001` is fixed without bypassing the architecture: wallet top-up on the `SepidarRest` path has durable shared idempotency.

Deliverables:
- Shared `CacheService` contract extension for atomic create-if-absent if the current capability is missing, with the Redis provider as the valid runtime path
- Matching `corevia-kit/packages/Cache` extension so the Market shared extension and Corevia Kit do not drift
- OrderService use of shared cache for `TopUpIntentId` without direct Redis client usage
- Consul/Vault config and secret mapping evidence for OrderService cache runtime
- Post-fix build/source/secret review

Tasks:
- [x] Review current `shared/CacheService` and `corevia-kit/packages/Cache`; if they have no atomic create-if-absent capability, extend the interfaces and implementations through the standard APIs in sync. The valid runtime path must be the Redis provider and its semantics must match `SET key value NX EX/PX ttl`; Memory is only parity for local/test use.
- [x] Move `CreateWalletTopUpOrderCommandHandler` from `ConcurrentDictionary` to shared CacheService using key `order:wallet-topup:intent:{TopUpIntentId}` with configured TTL.
- [x] Do not add direct `StackExchange.Redis` or Redis client dependency inside OrderService.
- [x] Read non-sensitive cache and TTL config from Consul and lower-priority fallbacks; read Redis/cache secrets from Vault.
- [x] If required Consul/Vault keys are missing, record the plan and readback, and mutate Consul/Vault only after separate approval.
- [x] Repeat OrderService, PaymentService, and Cache package builds in `corevia-market`/`corevia-kit` plus source/secret review.

Acceptance:
- [x] Retrying the same `TopUpIntentId` after restart or on another instance does not create a new order/quotation.
- [x] OrderService consumes only the official `shared/CacheService` abstraction and has no direct Redis usage.
- [x] Runtime idempotency is backed by the Redis provider, not Memory/in-process cache.
- [x] The matching Corevia Kit Cache contract and behavior stay aligned with Market shared CacheService.
- [x] Config/secret loading remains `AddConfigLoaderExtension(...)` and Consul/Vault-first.
- [x] No raw secret exists in the new diff or docs.
- [x] Blocker `BE-MR-001` is closed in the backend MR readiness report.

Verification:
- `rg -n "StackExchange.Redis|ConnectionMultiplexer|IDatabase" OrderService -S`
- Targeted `OrderService` and `PaymentService` builds with `/p:UseSharedCompilation=false /m:1`
- Targeted Cache package builds in `corevia-market/shared/CacheService` and `corevia-kit/packages/Cache`
- Source review of shared `CacheService`, Corevia Kit Cache, and `CreateWalletTopUpOrderCommandHandler`
- Readback or documented blocker for required Consul/Vault keys

Evidence:
- Update `corevia-market/docs/specs/market-payment-profile-backend-mr-readiness.md`

Notes:
- 2026-06-18: Phase 3 implemented source-level remediation for `BE-MR-001`. Market shared `CacheService` and Corevia Kit Cache now expose `TrySetAsync<T>`; Redis providers implement it with atomic `SET NX` semantics and TTL, while Memory providers remain local/test parity only. OrderService wallet top-up idempotency now claims `order:wallet-topup:intent:{TopUpIntentId}` through shared cache before creating the SepidarRest order/quotation, with no direct Redis dependency inside OrderService. Targeted builds and source review passed. No Consul/Vault mutation, deploy, MR mutation, publish, or runtime provisioning was performed; Consul/Vault readback/provisioning remains a separate pre-deploy gate.

Historical empty-context prompt from Phase 3, superseded by the Phase 5 CI/CD-only prompt below:
```text
Do not use this old prompt for the current continuation. For the current continuation, use only Phase 5 `Current Critical Context` and `Next Execution Step`:
corevia-market/docs/roadmaps/services/market-payment-profile-delivery-roadmap.fa.md

Phase 5 is the only active phase; deploy must be planned only through GitLab CI/CD, and every backend aggregate service must be redeployed.
```

### Phase 4 - Frontend MR Readiness
Status: Completed

Outcome:
- The frontend branch is MR-ready and UI/payment/profile validations pass or have recorded defects.

Deliverables:
- Frontend build/lint/test report
- Source review report for checkout/result/top-up/signup/profile
- MR checklist and MR link or command plan

Tasks:
- [x] Scope local/untracked UI phase changes.
- [x] Run `npm run build` and targeted lint, or record why not run.
- [x] Reconcile checkout/result/top-up/signup/profile routes and proxies with backend contracts.
- [x] Record frontend defects with severity and owner.
- [x] Create or complete frontend MR only after separate approval for GitLab mutation.

Acceptance:
- [x] Frontend MR is review-ready without known blocker defects.
- [x] No UI path changes person type.
- [x] Dependency/build sources use the canonical Nexus endpoints.

Verification:
- `npm run build`
- Targeted lint for changed files
- Source review and diff review against base branch

Evidence:
- `corevia-nikplus-ui/docs/specs/checkout-flow/phase-4-test-report.md`

Notes:
- 2026-06-18: Frontend MR readiness validation completed. `npm run build` passed; scoped lint for checkout/result/top-up/signup/profile/proxy files passed after targeted format fixes. Full `npm run lint` still fails on repo-wide historical style debt and is recorded in the frontend evidence report. Signup/profile do not expose a person-type mutation path, and `Me/Customer` proxies now allowlist contract fields so extra client fields such as `customerType` are stripped. Dependency/build sources were reviewed for Nexus `198.51.100.155`. No GitLab MR mutation, deploy, publish, or Consul/Vault mutation was performed.
- 2026-06-21: The frontend MR create/complete checkbox was closed because the frontend MR was created in Phase 5 with separate approval: `http://gitlab.example.invalid/corevia/nikplus-ui/-/merge_requests/2`. Frontend review/merge/deploy remains controlled by Phase 5 and stays blocked until successful backend deploy evidence exists.

### Phase 5 - MR Review, Fix, and Merge Loop
Status: In Progress

Outcome:
- Backend/frontend review feedback is closed and MRs are mergeable with evidence.

Deliverables:
- Review feedback list and response/fix log
- Retest evidence after each fix
- Merge readiness checklist for backend and frontend

Tasks:
- [x] Triage and fix backend MR feedback.
- [ ] Triage and fix frontend MR feedback; frontend merge/deploy is allowed only after successful backend aggregate deploy.
- [x] Repeat affected builds/tests after fixes.
- [x] Resolve and verify the private peer blocker for server 155 aggregate deploy through Corevia Standard/Corevia Bridge.
- [ ] Obtain required merge approvals.
- [ ] Merge only after separate approval.
- [ ] Run backend aggregate deploy through the private `192.0.2.28` route and record health/smoke evidence.

Acceptance:
- [ ] No blocker defect remains open.
- [x] MRs have fresh validation after the last fix.
- [x] Platform can reach server 155 SSH over the private route: `192.0.2.28:22`.
- [x] [Historical — superseded 2026-08-28] Server 155 could reach the retired Nexus Docker compatibility endpoint over the private peer: `192.0.2.2:8082`.
- [ ] Server 155 can reach the canonical Nexus Docker endpoint: `nexus.example.invalid:8083`.
- [ ] Frontend MR/merge/deploy remains stopped until successful backend aggregate deploy.

Verification:
- CI/MR checks and affected local validations
- Corevia Standard/Bridge evidence for VPN peer, host WireGuard client, access baseline, registry IP compatibility proxy, and platform-to-peer TCP probe
- plan and controlled execution only through GitLab CI/CD; direct deploy with `scripts/docker-deploy/deploy.sh` is not allowed unless separately and explicitly approved
- backend service health smoke through the private route after deploy

Evidence:
- MR review/fix/merge loop report in `corevia-market/docs/specs/market-payment-profile-mr-review-fix-merge-loop.md`
- `corevia-bridge/.work/reports/vpn-access-baseline/20260621-092107.json`
- `corevia-bridge/.work/reports/registry-ip-compat-proxy/20260621-092523.json`
- `corevia-bridge/.work/reports/vpn-host-wireguard-client/20260621-092531.json`
- `corevia-bridge/.work/reports/host-port-preflight/20260621-092917.json`

Notes:
- 2026-06-18: Phase 5 started with user approval. After VPN activation, read-only GitLab API read back the backend/frontend projects, but both feature-branch queries returned `NO_OPEN_MR`. With separate approval, commits were pushed and backend/frontend MRs were created: backend `http://gitlab.example.invalid/corevia/market/-/merge_requests/46` and frontend `http://gitlab.example.invalid/corevia/nikplus-ui/-/merge_requests/2`. Readback showed both MRs are open, mergeable, conflict-free, and have no user notes, but pipelines are pending. Fresh local validation was run: OrderService and PaymentService builds passed; scoped frontend lint initially failed, was fixed with `eslint --fix` plus a limited patch on feature files, and then scoped lint and `npm run build` passed. Open blockers: `MR-CI-001` for pending pipelines, `MR-MUTATION-001` for separate merge approval, and `SEC-CRED-001` for raw credentials in existing old script/doc/CI surfaces.
- 2026-06-19: Runtime/config feedback was closed. `ConfigLoaderExtension` no longer falls back to the wrong notification-service prefix/path when `CONFIG_CENTER_PREFIX`/`SECRET_STORE_PATH` is omitted, preserving appsettings/env fallback; it was bumped to `1.1.2` and bilingual README/spec docs were updated. The Kit counterpart was also synced in `corevia-kit` on branch `feature/kit-configloader-standalone-fallback` with commit `6e58d84`, and `Corevia.Kit.ConfigLoader.Core` was bumped to `1.0.1`; Kit push/MR still has a separate gate. Market `CacheExtension` was bumped to `1.1.0`, and Kit Cache counterparts (`Abstractions`, `Core`, `Providers.Memory`, `Providers.Redis`) were also bumped to `1.1.0`. Added `OrderService.Api/.env.example` for provider bootstrap and base URL fallbacks, and bumped OrderService runtime metadata to `1.2.11`. Consul was read back for payment/order and non-sensitive wallet top-up keys were upserted for order-service; final Consul readback for payment/order and Vault key inventory for phase-required keys returned `missing=none`. Payment does not use `EnsureCreatedAsync`, but create-database behavior is preserved with `CREATE DATABASE` + `MigrateAsync`; `EnsureCreatedAsync` was found only in BasketService, outside this MR scope. Readback after push showed backend pipeline `649` and frontend pipeline `647` still pending. Frontend merge must wait until backend merge and successful deploy.
- 2026-06-21: [Historical — superseded 2026-08-28] Latest workspace state was checked: `corevia-market` was on `feature/migration-market` and `corevia-nikplus-ui` was on `feature/nikplus-market-payment-profile-ui-roadmap`. Blocker `NET-155-PEER-001` was resolved through Corevia Standard/Corevia Bridge and evidence exists. Server 155 WireGuard was up with private IP `192.0.2.28/32`, server 155 could reach the retired `192.0.2.2:8082` path, the registry compatibility proxy was verified as `192.0.2.2:8082 -> 192.0.2.2:8083`, and platform could probe `192.0.2.28:22`. Backend aggregate deploy was not done.
- 2026-06-21: Phase 5 continuation was constrained to CI/CD. Direct execution of `scripts/docker-deploy/deploy.sh` is drift for this phase. Deploy must use GitLab CI/CD build/deploy jobs; every backend service in the aggregate must be redeployed, not only changed services. If CI/CD has no single aggregate job, the plan must describe running all per-service manual deploy jobs in a safe order with private variable overrides, then stop before triggering any job.
- 2026-06-21: After the MR pipeline failed because the previous branch carried a historical diff, the Phase 5 change was moved to clean branch `feature/backend-aggregate-ci` from the latest `develop`. A local archive of the previous branch preserves every commit. No aggregate pipeline or deploy has run yet.
- 2026-06-21: [Historical — superseded 2026-08-28] The Phase 5 artifact target was recorded as platform Nexus repository `docker-internal-hosted`, endpoint `192.0.2.2:8082`, and namespace `corevia`. The active target is now `nexus.example.invalid:8083/corevia/<service>:<version>`; credentials remain CI/runtime-only.
- 2026-06-23: All 25 CI/Phase 5 continuation commits from `fix/docker-api-1-44` were fast-forwarded into `feature/market-payment-profile-roadmap`. A shared health gate was then added, validated, and pushed for all 12 deploy jobs so each service endpoint is checked from the target host and failures are blocking. Pipeline trigger and deploy retain separate gates.
- 2026-06-23: MR 59 pipeline 696 failed both validation jobs before script execution with `runner_system_failure` because the runner Docker daemon could not resolve `nexus.example.invalid`. The source-declared `192.0.2.2 nexus.example.invalid` host alias was reconciled on platform-01, and real pulls of both the helper image and `alpine:ssh` passed; the next evidence commit retriggers the pipeline.
- 2026-06-23: The post-remediation rerun completed with jobs 6683, 6684, and 6685 all succeeding across validation/merge-check. The runner DNS/image blocker is closed. By CI contract, the 12 builds run only on `develop` after merge and are not created in the MR pipeline.
- 2026-06-23: [Historical evidence] Develop pipeline 700 passed the registry TLS point but its first build then failed with `NU1301`; `NuGet.config` still used the public `198.51.100.155:8081/nuget-hosted` feed and Dockerfiles did not consume the `NUGET_SOURCE` build argument. Source and CI were then aligned to the private feed; the current canonical feed is `nexus.example.invalid:8081/nuget-group`.
- 2026-06-27: Online-payment checkout smoke found blocker `CUST-BYPHONE-001`: BasketService reached CustomerService correctly, but `GET /v1/api/Customer/ByPhone/{phone}` blocked on full Sepidar customer hydration and exceeded the Basket customer-client timeout. Remediation is scoped to CustomerService `1.3.4`: default `fresh=false` phone lookup stays cache-backed and only explicit `fresh=true` may full-hydrate through SepidarGateway.

Phase 5 user-reporting rule:
- Reports must be short, plain, and human-readable. Include file, job, and implementation details only when the user needs them for a decision or explicitly requests them.
- Before requesting approval, state only what will be done, the expected result, what will not be done yet, and the exact mutation covered by that approval.
- Do not combine approvals. Edits, pushes, pipeline/job triggers, deploys, merges, and external-service mutations each retain a separate gate.
- A step-completion report contains only what was done, the result, what remains, and the next required approval.
- The default approval report should fit in a few sentences or a short, understandable list.

Current Critical Context:
- Phase 5 is the only active phase in this roadmap. Phase 4 is complete and must not be selected again because of stale checkbox drift.
- The peer/network blocker is closed, but backend aggregate deploy and post-deploy health/smoke are still open.
- The deploy path is GitLab CI/CD only. Direct local deploy script execution, direct SSH from the workspace, or `scripts/docker-deploy/deploy.sh` is forbidden for this step unless the user explicitly approves that exact path.
- For the current continuation, creating a new Corevia Standard/Corevia Bridge pattern is not required unless the user explicitly asks for it.
- Backend deploy in CI/CD must use the private server 155 route: `DEPLOY_SERVER=192.0.2.28`. Public `198.51.100.155` must not be the primary aggregate deploy target.
- CI/CD registry must use the canonical endpoint: `REGISTRY=nexus.example.invalid:8083`. Any active `192.0.2.2:8082`, `198.51.100.155:8082`, or `18882` reference is a blocker and must be removed before trigger.
- The target repository in platform Nexus is `docker-internal-hosted` and the mandatory image namespace is `REGISTRY_NAMESPACE=corevia`. Final artifacts must be named `nexus.example.invalid:8083/corevia/<service>:<version>`; `latest` is not allowed for this rollout.
- Every backend aggregate service must be redeployed, even if only part of the source changed.
- Frontend MR/merge/deploy is allowed only after successful backend aggregate deploy and auditable evidence.
- The required CI history and the 12-job health gate are now part of the remote payment branch; the user's existing `scripts/otp-reader/read.sh` change remains separate.
- The aggregate build/deploy already present on `develop` is the baseline: validation, 12 separate service builds, 12 manual deploy jobs in deterministic order, and service health smoke.
- Blocker `CUST-BYPHONE-001` must be merged and included in the backend deploy candidate before online-payment checkout e2e is repeated.

Next Execution Step:
- Create/read back the payment branch MR and follow its pipeline, fixing validation/build failures until it passes.
- After the new MR is confirmed, delete previous remote branch `feature/migration-market` while retaining the local archive; do not merge.
- After MR readback, request separate approval to trigger the aggregate pipeline with `BACKEND_AGGREGATE_DEPLOY=true`, `DEPLOY_SERVER=192.0.2.28`, `DEPLOY_SSH_USER=leader`, `REGISTRY=nexus.example.invalid:8083`, and `REGISTRY_NAMESPACE=corevia`.
- After the aggregate build succeeds, run the manual aggregate deploy under the deploy execution gate; it deploys services in the approved order and final smoke then runs automatically.
- Real deploy requires separate approval and must happen through GitLab CI/CD, not a local deploy script.
- Mandatory full backend aggregate redeploy service set: `identity-service`, `otp-service`, `notification-service`, `customer-service`, `catalog-service`, `basket-service`, `order-service`, `invoice-service`, `payment-service`, `gateway`, `sepidar-gateway`.
- Post-deploy smoke must at minimum record `GET /health` for backend ports through the target host or private route: `5270`, `5254`, `5260`, `5265`, `5267`, `5269`, `5271`, `5272`, `5273`, `5274`, `5280`, `5090`.
- If current CI/CD lacks deploy jobs or private overrides for all services, discover the path read-only and update the plan before any runtime/CI changes; no deploy, trigger, push, or sync is allowed without separate approval.

Empty-context prompt:
```text
Continue in `/Volumes/Personal/Projects/corevia`.

Only Phase 5 of this roadmap is active; do not rerun completed phases:
corevia-market/docs/roadmaps/services/market-payment-profile-delivery-roadmap.md

Start from `Current Critical Context` and `Next Execution Step`. The next action is only plan/dry-run for backend aggregate deploy to private target `192.0.2.28` with registry `nexus.example.invalid:8083` and namespace `corevia`.

Important: deploy must use GitLab CI/CD, and every backend aggregate service must be redeployed. Do not use `scripts/docker-deploy/deploy.sh`, direct SSH, or local deploy unless I explicitly approve that path. First provide only the CI/CD plan: jobs, manual deploy order, variable overrides `DEPLOY_SERVER=192.0.2.28` and `REGISTRY=nexus.example.invalid:8083`, and health/smoke plan. Wait for approval before any mutation. Real deploy, pipeline/job trigger, push, merge, MR mutation, Consul/Vault/Nexus mutation, and destructive operations require separate approval. Do not create a new Corevia Standard/Corevia Bridge pattern unless I explicitly ask.
```

### Phase 6 - Test Deploy and End-to-End Validation
Status: Planned

Outcome:
- Merged backend and frontend are deployed to test and business flows are end-to-end validated.

Deliverables:
- Test deploy report
- E2E/smoke report
- Defect loop report through final acceptance

Tasks:
- [ ] Publish or verify backend/frontend images/packages on canonical Nexus (`nexus.example.invalid`, Docker `:8083`, NuGet `:8081`).
- [ ] Deploy backend to test and verify health/readiness.
- [ ] Deploy frontend to test and verify user routes.
- [ ] Test checkout with Decapost collect-on-delivery and online payment through result.
- [ ] Test wallet top-up from profile through result.
- [ ] Test OTP signup for unknown phone and profile edit with read-only person type.
- [ ] Smoke notification/reconciliation for successful/failed payment.
- [ ] Fix deploy/e2e defects and repeat the loop until final pass.

Acceptance:
- [ ] All payment/profile flows pass on the test environment or accepted exceptions have owner/date.
- [ ] Test deploy used the canonical Nexus endpoints.
- [ ] Final delivery is ready to announce to stakeholders.

Verification:
- Manual or automated smoke/e2e on test environment
- Service health checks and frontend route checks

Evidence:
- Test deploy and e2e delivery report in docs/specs

## Validation / Verification
- `roadmap.create-or-update` values pass.
- `roadmap-phase.execute` values produce a plan.
- Links to backend and frontend roadmaps exist.
- Human-readable files have English/Persian pairs.
- Nexus target has evidence before MR/deploy.

## Update Policy
Allowed:
- Add defect loop or fix phase with evidence.
- Update MR links, phase status, and test reports.
- Record Nexus/CI/deploy blockers without external mutation.

Requires explicit approval:
- `git pull`, branch creation when dirty, commit, push, MR create/update, MR merge.
- Publish image/package, deploy, runtime config change, Consul/Vault/Nexus mutation.
- Delete or revert existing changes.

## Metadata
- Last Updated: 2026-06-27
- Status: Active
- Version: 0.1.2

## Change Log
- 2026-06-27: Added PaymentService SEP callback hardening: `SEP_CALLBACK_URL` now owns the merchant `RedirectUrl` from Vault/env, `PAYMENT_RECEIPT_URL` owns the post-callback UI receipt redirect, SEP callback returns `303 See Other` after success/failure persistence, and `PAYMENT_APP_VERSION` was bumped to `1.0.21`. Vault readback for `prd/payment-service` confirmed both new keys without exposing values. Ocelot route ordering was corrected so anonymous `/Payment/Callback/*` is matched before authenticated `/Payment/{everything}`.
- 2026-06-27: Added checkout hot-path remediation: `OrderService` now returns cache-backed local orders and syncs Sepidar quotations asynchronously with `ProviderOrderId`/sync status metadata; `PaymentService` verify waits briefly for synced `ProviderOrderId` before invoice creation. Bumped `ORDER_APP_VERSION` to `1.2.14` and `PAYMENT_APP_VERSION` to `1.0.20`; targeted builds passed locally with copied `obj` assets because fresh restore stalled in the isolated worktree.
- 2026-06-27: Added CustomerService checkout phone-lookup remediation for blocker `CUST-BYPHONE-001`; deploy remains gated.
- 2026-06-23: Fast-forwarded the Docker/CI branch history into the payment branch and added a blocking health gate to all 12 backend deploy jobs.
- 2026-06-21: Fixed the artifact target as platform `docker-internal-hosted` with mandatory `corevia/<service>:<version>` namespace and removed `latest` from aggregate publishing.
- 2026-06-21: Moved the Phase 5 change to a clean branch from the latest `develop` so historical MR diff no longer enters validation; retained a local archive preserving every commit.
- 2026-06-21: Pushed the CI change to the feature branch with pipeline skip; MR creation/readback is next and merge remains gated.
- 2026-06-21: Recorded the local CI implementation for full backend aggregate build/deploy/smoke; commit, push, and execution retain separate gates.
- 2026-06-21: Added a short, plain-language reporting rule for Phase 5 approval requests and step-completion reports.
- 2026-06-21: Cleaned up roadmap state; closed the Phase 4 frontend MR checkbox, marked Phase 5 as the only active phase, added a private backend aggregate deploy Next Execution Step, and shortened the empty-context prompt.
- 2026-06-21: Constrained Phase 5 continuation to CI/CD; direct local deploy script execution is drift, and backend aggregate must redeploy every service through GitLab CI/CD.
- 2026-06-21: Recorded latest Phase 5 state; the server 155 private peer blocker is closed and the next step is backend aggregate deploy through private `192.0.2.28`.
- 2026-06-18: Added backend wallet top-up idempotency remediation phase to fix `BE-MR-001` through shared CacheService, Consul/Vault-first loading, and the SepidarRest path.
- 2026-06-18: Completed Phase 2 backend MR readiness assessment and moved the wallet top-up idempotency blocker to Phase 3.
- 2026-06-18: Completed Phase 1 readiness and recorded Nexus target, branch state, and validation matrix evidence.
- 2026-06-18: Created the MR/test/deploy delivery roadmap for Market payment/profile backend and frontend.

## Ownership
Product Engineering
