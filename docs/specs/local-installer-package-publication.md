[فارسی](./local-installer-package-publication.fa.md)

# Local Installer Package Publication

## Purpose

Publish customer-neutral local-service packages whenever a canonical Market service version changes, and synchronize installer configuration templates whenever a checked-in service example changes.

## Scope

Applies to the Market-to-bootstrap-installer downstream GitLab pipeline and the eight services declared in the installer service registry.

## Prerequisites

- The service's real `*_APP_VERSION` value is increased.
- Every implementation or runtime behavior change must increase the owning service's real version before commit; publishing a changed binary under the previous immutable version is forbidden.
- The bootstrap-installer project permits the Market project job token.
- Nexus credentials are protected variables of the downstream project.

## Configuration

For package publication, Market passes `MARKET_REF`, `MARKET_BASE_REF`, `COREVIA_RELEASE_KIND=market-services`, and `COREVIA_SERVICE_IDS=auto`. For template synchronization it passes the same refs with `COREVIA_RELEASE_KIND=market-config-templates`.

The blocking example-contract job runs from the versioned internal
`corevia/bootstrap-installer-ci:1.0.0` image. It does not install Ruby or Git
from public Alpine repositories during a pipeline.

## Run / Usage

A commit on `wc-develop` that changes a registered service `.env` version file triggers `corevia/bootstrap-installer`. The downstream pipeline compares the two Market refs, builds only changed services for all supported RIDs, and publishes immutable archives to the temporary Nexus.

A commit on `wc-develop` that changes a registered service `.env.example` or `appsettings.example.json` starts a template-only downstream pipeline. `appsettings.example.json` is the authoritative Consul template contract and `.env.example` is the environment/Vault declaration contract after installer bootstrap keys and the service version key are excluded. Real `.env` and `appsettings.json` files are not template inputs. Template-only changes do not rebuild or republish service binaries.

Example files are protected source contracts and must never be deleted. Any implementation change that adds, removes, renames, reshapes, or changes the behavior/default of a configuration or secret key must update the affected example file in the same merge request. Market CI rejects missing example pairs, missing real-source keys, and changes to `.env` or `appsettings.json` that omit the corresponding example update.

Example-only commits remain template-only changes: neither `.env.example` nor
`appsettings.example.json` requires a service binary version bump by itself.
Conversely, implementation changes in `DidarSyncService` (deprecated but still
registered pending a later removal) are subject to the same mandatory `.env`
and `.csproj` version-source gates as the other registered services, so its
package release trigger cannot be silently skipped. `WooSyncService` was
removed entirely from the monorepo and migrated to the `corevia-sync` repo as
a Woo provider, so it is no longer part of this registry.

A change to the cross-project `.gitlab-ci.yml` contract performs a full registry reconciliation so the initial canonical paths and later CI migrations cannot leave an existing service version unpublished.

Customer profiles are outside this trigger. A customer receives a newer service only after that customer's checked-in profile explicitly references the version and is committed.

## Validation

- Market trigger rules cover every version file in the installer registry.
- Market template trigger rules cover both example files for every registered service.
- Changed-service detection uses example paths for template synchronization and version files for package publication.
- Consul additions, removals, and value changes follow `appsettings.example.json`; Vault declarations follow `.env.example` plus profile-required secrets.
- Every Market API keeps its example pair and configuration/secret changes update that pair in the same merge request.
- Example-only changes do not satisfy or activate the binary service release gate.
- DidarSync implementation changes require their real service version sources.
- Example validation uses the prebuilt internal CI toolchain without runtime package installation.
- Downstream builds use the exact Market commit SHA.
- Existing immutable paths must contain identical bytes; every upload is read back.

## Troubleshooting

If no downstream pipeline starts, verify that either the real service version file or one of the two example files changed and that the commit reached `wc-develop`. A `403` clone failure requires cross-project job-token authorization or a protected `MARKET_REPOSITORY_URL`.

## Change Log

- 2026-09-22: Removed `WooSyncService` from the installer service registry text; it was removed entirely from the monorepo and migrated to `corevia-sync` as a Woo provider. `DidarSyncService` remains registered and now marked deprecated pending a later removal.
- 2026-07-24: Kept example-only synchronization independent from binary
  publication and added the missing WooSync/DidarSync service-version gates.
- 2026-07-24: Added example-driven synchronization of installer Consul/Vault templates without rebuilding service binaries.
- 2026-07-24: Protected Market example contracts and added a blocking example-coverage CI guard.
- 2026-07-24: Added version-file-triggered publication of customer-neutral local installer services.

## Ownership

Platform Engineering.
