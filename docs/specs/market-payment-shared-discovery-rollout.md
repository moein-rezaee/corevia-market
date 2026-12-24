[فارسی](./market-payment-shared-discovery-rollout.fa.md) | [Roadmap](../roadmaps/market-payment-profile-roadmap.md)

# Market Payment Shared ServiceDiscovery Rollout

## Purpose
The `shared/ServiceDiscoveryExtension` change caused every service whose build job watches `shared/**/*` to publish again. Because images are immutable, the services that failed the previous pipeline with `Bump the service application version before publishing this image` need fresh version sources.

## Scope
- Record the service versions that must publish again for the shared extension rollout.
- Record the dependency on the matching `corevia-kit` change.

Out of scope:
- Payment business-flow code changes.
- Operational Consul/Vault mutation.

## Prerequisites
- The previous Market shared ServiceDiscovery MR has been merged.
- The previous pipeline showed immutable-image failures for the listed services.

## Configuration
- Each service version source is read from the API `.env` and `.csproj`.
- Fallback base URLs are runtime fallbacks only and do not replace discovery/catalog resolution.

## Bumped Versions
- BasketService: `1.1.58`
- CatalogService: `1.2.14`
- CustomerService: `1.3.5`
- Gateway: `1.0.21`
- IdentityService: `1.0.31`
- InvoiceService: `1.0.46`
- OTPService: `2.0.9`
- OrderService: `1.2.15`
- RubikaBotService: `1.0.14`
- SepidarGateway: `1.0.35`

`PaymentService` and `NotificationService` already published after the shared extension change in the previous pipeline; this MR does not touch them to avoid triggering unnecessary fresh builds.

## Contract
- The matching loopback guard in `corevia-kit` must be merged and published before services rely on the Kit package long term.
- If Consul advertises `localhost` or `127.0.0.1` for a dependency, the resolver must ignore that endpoint and continue to the next candidate or runtime fallback.
- The fallback base URL is only an operational rescue path; the primary dependency source must remain service discovery and correct catalog/service registration.

## Run / Usage
- Use this spec with the unified payment roadmap for the Market version-bump MR.
- After merge, deploy must publish fresh image tags for the listed services.

## Validation / Verification
- `scripts/docs/enforce-change-policy.sh --ci origin/develop`
- Build/publish pipeline for the listed services passes without immutable-image errors.

## Troubleshooting
- If immutable image errors return, that service still lacks a fresh version source or the pipeline used an older branch.
- If service discovery still resolves loopback, fix the operational Consul service registration.

## Acceptance
- Version gates pass for the services above.
- Documentation/spec gates detect this spec and the unified roadmap.
- After deploy, wallet top-up and online checkout smoke tests follow the unified roadmap.

## Change Log
- 2026-07-02: Recorded shared ServiceDiscovery service-version rollout.

## Ownership
Backend Engineering
