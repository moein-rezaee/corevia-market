[فارسی](./CI_TESTING_PIPELINE.fa.md)

# CI TESTING PIPELINE

Last Updated: 2026-04-24
Owner: QA and Platform Engineering
Status: Active
Version: 1.0.5

## Purpose
Define repository-level testing guidance for CI TESTING PIPELINE.

## Scope
- Test strategy and implementation guidance
- Validation expectations in CI/CD
- Contract alignment with service behavior

## Prerequisites
- Relevant test frameworks are installed
- Access to service/frontend test commands

## Configuration
- Parent index: [README.md](./README.md)
- Global standards: [../standards/DOCUMENTATION_STANDARD.md](../standards/DOCUMENTATION_STANDARD.md)

## Run / Usage
1. Apply this guide when adding or modifying tests.
2. Run local test commands before commit.
3. Keep tests and specs aligned.

## CI Governance Flow
1. `validate` stage runs before build and enforces repository change policy plus docs audit.
2. `docs` governance checks validate the changed Markdown source only.
   They do not install a site generator or publish a documentation site.
3. `merge-check` confirms merge-request governance passed.
4. Merge-request pipelines stop after governance stages and do not run service build/deploy jobs.
5. Direct pushes to `develop` continue into `build` and `deploy` only after the governance stages succeed.
6. Backend-only pushes to `develop` must still produce a valid pipeline without a documentation publication job.
7. When repository-level GitLab workflow files change, impacted service build jobs on `develop` may be re-materialized so fresh images can still be produced after CI-rule fixes.
8. Documentation governance checks must remain independent of service build/deploy jobs.
9. Merge-request documentation checks remain blocking; no documentation publication dependency may stop impacted service builds.

## Required Gates
- `merge_request_event` pipelines must exist for merge validation.
- Missing required service/shared-extension version bumps fail the pipeline.
- Missing required docs/spec updates fail the pipeline.
- A failed governance stage must block later build/deploy stages.
- `infrastructure/` and `../corevia-nikplus-ui/` must retain separate CI/CD pipelines instead of being validated by the root repository pipeline.

## Validation / Verification
- Test results are deterministic.
- CI checks pass for changed modules.

## Troubleshooting
- Review logs and flaky patterns for intermittent failures.
- Update fixtures/mocks when contracts change.

## Change Log
- 2026-04-24: Hardened the root docs documentation site build job to write an explicit Nexus `.npmrc`, enable global `always-auth`, and fall back from `npm ci` to `npm install` when the root lockfile is temporarily out of sync, so direct `develop` pipelines do not fail the docs stage before impacted service builds can run.
- 2026-04-24: Kept root docs validation blocking on merge requests but made it non-blocking on direct `develop` pushes so service image builds can continue even when the root docs dependency mirror lags behind.
- 2026-04-24: Direct `develop` pushes that change root GitLab workflow files now re-materialize the `order-service` and `invoice-service` build jobs so CI-rule fixes can still rebuild the affected service images.
- 2026-04-23: Aligned the root docs deploy job with the same change filters as the documentation site build job so backend-only pushes to `develop` no longer fail pipeline creation on a missing `needs` dependency.
- 2026-04-22: Routed the root docs validation install step through the internal Nexus npm registry so CI does not hang on external npm resolution.
- 2026-04-22: Added deploy-time HTTP retry logic for the root docs site so transient startup lag does not fail healthy deployments.
- 2026-04-22: Hardened the root documentation site bundler shim to tolerate hoisted/local dependency layouts and declared the docs `deploy` stage explicitly in the root CI include.
- 2026-04-22: Limited the root docs build job to merge requests that actually change docs-site inputs so routine backend merge validation no longer waits on unnecessary documentation site installs.
- 2026-04-21: Added the documentation site bundler compatibility shim and excluded non-site operational markdown files from the root docs build.
- 2026-04-18: Restricted the root CI guide to monorepo governance and removed infrastructure/frontend docs gates from the root pipeline.
- 2026-04-18: Added CI governance flow for merge-request validation and mandatory pre-build policy gates.
- 2026-04-12: Initial testing sub-guide created.

## Ownership
- QA Team
- Platform Engineering
