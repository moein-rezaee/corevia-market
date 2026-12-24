# Nexus Proxy Package Retention

[English](./README.md) | [فارسی](./README.fa.md)

## Purpose

API-driven retention for Nexus proxy repository caches on `srv-nikplus-155`. It removes old cached components (NuGet/npm proxy caches only) through the Nexus REST API instead of touching raw blob files directly.

## Scope

- Nexus proxy repositories only: `nuget.org-proxy` and `npm-proxy`.
- Hosted repositories such as `nuget-hosted` are explicitly rejected by the script and never touched.
- Dry-run is the default mode; deletion only happens with `--apply`.

## Prerequisites

- `bash`
- `curl`
- `jq`
- Network access to the Nexus REST API (`$NEXUS_BASE_URL`)
- Nexus credentials with delete permission on the target proxy repositories

## Configuration

| Variable              | Description                                  | Default                          |
| ---------------------- | --------------------------------------------- | --------------------------------- |
| `NEXUS_BASE_URL`       | Nexus API base URL                            | `http://198.51.100.155:8081`        |
| `NEXUS_REPOSITORIES`   | Comma-separated proxy repositories to process | `nuget.org-proxy,npm-proxy`       |
| `NEXUS_USER`           | Nexus username (required for delete access)   | unset                             |
| `NEXUS_PASS`           | Nexus password (required for delete access)   | unset                             |

Credentials must be supplied at runtime via environment variables; no default credential is embedded in the script.

## Run / Usage

```bash
cd scripts/nexus-package-retention
export NEXUS_USER=admin
export NEXUS_PASS='***'

# Preview only (default): report components older than 180 days
./nexus-package-retention.sh --older-than 180 --report /tmp/nexus-package-retention.tsv

# Apply deletion non-interactively
./nexus-package-retention.sh --apply --yes --older-than 180
```

Options: `--nexus-url URL`, `--repos CSV`, `--older-than DAYS` (default `180`), `--apply`, `--yes`/`-y`, `--report FILE`, `--help`/`-h`.

Deletion goes through the Nexus REST API (`DELETE /service/rest/v1/components/{id}`); it never deletes raw files under `nexus/data/blobs`. Run Nexus's own blob-store cleanup/compact task separately after verification to reclaim disk space.

## Validation / Verification

- Run with `--older-than <N>` and no `--apply` first; review the printed/`--report` output before applying.
- Confirm each processed repository is one of `nuget.org-proxy` or `npm-proxy`; the script exits with an error on any other repository name.

## Troubleshooting

- `curl and jq are required`: install both before running.
- `Refusing non-proxy repository: <name>`: the script only accepts `nuget.org-proxy` and `npm-proxy`; remove other names from `--repos`/`NEXUS_REPOSITORIES`.
- HTTP `401`/`403` on delete: verify `NEXUS_USER`/`NEXUS_PASS` have delete permission on the target repository.

## Change Log

- 2026-07-30: Initial script and documentation.
- 2026-09-17: Retargeted onto `develop` and brought documentation into Corevia Standard compliance (bilingual cross-links, required sections).

## Ownership

Product Engineering
