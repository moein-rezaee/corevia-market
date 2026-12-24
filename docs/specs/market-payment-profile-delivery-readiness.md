[فارسی](./market-payment-profile-delivery-readiness.fa.md) | [Roadmap](../roadmaps/services/market-payment-profile-delivery-roadmap.md)

# Market Payment/Profile Delivery Phase 1 Readiness Report

## Purpose
This report is the Phase 1 evidence for the payment/profile delivery roadmap. The phase only covered pre-MR readiness: branch state, Nexus destinations, possible drift, and the validation matrix for later phases. No MR, deploy, publish, merge, push, or external mutation was performed.

## Current Registry Correction (2026-08-28)
This document contains a historical Phase 1 snapshot. The active Market policy is now sourced from Corevia Bridge:
- Docker images and CI job/service images use `nexus.example.invalid:8083`.
- NuGet uses `http://nexus.example.invalid:8081/repository/nuget-group/index.json`.
- Active references to `192.0.2.2:8082`, `198.51.100.155:8082`, and `18882` are prohibited; old endpoint values retained below are historical evidence only.
- Market Dockerfiles restore through an ephemeral BuildKit secret generated from runtime `NEXUS_USER`/`NEXUS_PASSWORD`; repository `NuGet.config` contains no credentials.
- The remaining acceptance gate is runner-origin readback of the canonical endpoint and a successful replacement MR pipeline. This correction does not authorize merge, deploy, or external Nexus mutation.

## Execution
- Pattern: `roadmap-phase.execute`
- Phase: `Phase 1 - Nexus and Branch Readiness Gate`
- Approval run id: `20260618-135357-91a897757b`
- Date: 2026-06-18
- Mode: read-only scan and documentation after phase approval.

## Branch State
Backend repo `corevia-market`:
- Branch: `feature/market-payment-profile-roadmap`
- Upstream: `origin/feature/market-payment-profile-roadmap`
- Dirty files: `docs/roadmaps/roadmap.fa.md`, `docs/roadmaps/roadmap.md`
- Untracked delivery files before this phase: `.corevia/operations/market-payment-profile-delivery-roadmap-phase.values.yaml`, `.corevia/operations/market-payment-profile-delivery-roadmap.values.yaml`, `docs/roadmaps/services/market-payment-profile-delivery-roadmap.fa.md`, `docs/roadmaps/services/market-payment-profile-delivery-roadmap.md`

Frontend repo `corevia-nikplus-ui`:
- Branch: `feature/nikplus-market-payment-profile-ui-roadmap`
- Upstream: `origin/feature/nikplus-market-payment-profile-ui-roadmap`
- State: dirty with scoped payment/profile UI changes, generated CSS, docs, new result/signup/profile files, and new server API proxies.
- Decision: continue the existing frontend feature branch. Do not pull, rebase, or create a new branch from `develop` without separate approval.

## Historical Nexus Target Summary (2026-06-18)
Backend scan:
- Runtime Docker image defaults in service `Dockerfile` and `docker-compose.yml` files point to `198.51.100.155:8082`.
- Backend NuGet defaults point to `http://198.51.100.155:8081/repository/nuget-group/index.json` or the root Nexus feed under `198.51.100.155`.
- Docker build/deploy helper defaults point to `198.51.100.155:8082`.
- NuGet sync defaults point to `http://198.51.100.155:8081`; its upstream proxy remote remains `https://api.nuget.org/v3/index.json`, which is expected for mirror population and is not a runtime target.

Frontend scan:
- `.env.example` sets `NEXUS_REGISTRY`, `NEXUS_DOCKER_REGISTRY`, and `NEXUS_NPM_URL` to `198.51.100.155`.
- `Dockerfile` consumes `NEXUS_DOCKER_REGISTRY` and `NEXUS_NPM_URL`; runner fallback is `198.51.100.155:8082`.
- `docker-compose.yml` passes Nexus registry and npm variables into the build.
- `package-lock.json` resolves packages from `http://198.51.100.155:8081/repository/npm-hosted/`.
- Frontend sync scripts use public npm as upstream input for mirroring, then publish/check against Nexus; this is not a runtime dependency target.

## Historical Drift and Blockers (2026-06-18)
Endpoint drift:
- No blocker found for the primary backend/frontend build and runtime Nexus target. The expected target is consistently `198.51.100.155`.
- External URLs in docs, samples, canonical SEO, product media, localhost health checks, inter-service container URLs, and upstream mirror sources are not classified as Nexus target drift.

Security blocker for MR readiness:
- Existing backend/frontend sync and image helper scripts contain hard-coded default Nexus credentials. Values are intentionally not repeated here. Before Phase 2/3 MR readiness is declared clean, these defaults should be removed, masked, or converted to required environment variables.

Documentation/example drift:
- Example values such as `nexus.yourdomain.com`, `myregistry.io`, `nexus.internal`, and public registry URLs appear in documentation or helper usage examples. They are not runtime blockers, but should not be copied into deploy values.

## Pre-MR Delivery Plan
- Phase 2 backend readiness should start from the current backend branch and include build/test/source review evidence for Basket, Order, Payment, Invoice, Customer, Identity, OTP, and Notification surfaces.
- Phase 3 frontend readiness should preserve the current dirty frontend feature branch and scope the local/untracked UI changes before build/lint.
- MR mutation is not approved by this phase. If an MR already exists, record and update it only after separate approval.
- Deploy, image/package publish, Nexus mutation, Consul/Vault mutation, and merge remain separately gated.

## Validation Matrix
| Phase | Required validation | Evidence target |
| --- | --- | --- |
| Phase 2 | Targeted backend build/test, backend source review, diff/secret review | Backend MR readiness report |
| Phase 3 | `npm run build`, targeted lint/source review, route/proxy contract review, dependency source review | Frontend MR readiness report |
| Phase 4 | MR feedback triage, affected retest, CI/MR checks | MR review/fix/merge loop report |
| Phase 5 | Test deploy health checks, checkout/result, wallet top-up, OTP signup, profile edit, notification/reconciliation smoke | Test deploy and e2e delivery report |

## Acceptance Result
- Nexus target evidence recorded before MR/deploy: pass.
- Frontend branch state determined without losing local changes: pass.
- Nexus drift has blocker status or remediation plan: pass. No endpoint blocker found; security blocker recorded for later MR readiness.
- Current correction is implemented in the Market source; pipeline readback remains the final CI acceptance gate for this change.

## Verification Commands
```sh
git -C corevia-market status --short --branch
git -C corevia-nikplus-ui status --short --branch
rg -n "87\.107\.8\.155|NEXUS|REGISTRY|NUGET_SOURCE|NEXUS_NPM_URL" -S corevia-market
rg -n "87\.107\.8\.155|NEXUS|REGISTRY|NUGET_SOURCE|NEXUS_NPM_URL" -S corevia-nikplus-ui
corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/market-payment-profile-delivery-roadmap-phase.values.yaml
corevia-standards/bin/corevia-run apply --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/market-payment-profile-delivery-roadmap-phase.values.yaml
```

## Change Log
- 2026-06-18: Recorded Phase 1 readiness evidence, Nexus target, branch state, hard-coded credential security blocker, and validation matrix.
- 2026-08-28: Added the current canonical Nexus policy and recorded the Market remediation path without rewriting the historical Phase 1 evidence.
