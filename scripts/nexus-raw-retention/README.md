# Nexus Raw Package/Installer Retention

[English](./README.md) | [فارسی](./README.fa.md)

## Purpose

This script keeps only the latest N versions per package+platform group in a Nexus **raw hosted** repository (installers, packaged service builds) and deletes older components. Unlike `nexus-image-retention.sh` (which only handles Docker image tags), this script groups by a component's path with the semantic-version path segment removed, so it works regardless of prefix depth -- e.g. `installers/v1/<app>/<ver>/<platform>/...` and `packages/v1/services/<app>/<ver>/<platform>/...` are both recognized correctly.

Execution flow is two-phase, same as the image-retention tool:

1. Build and print a pre-delete report (per group: total versions, which are kept, which would be deleted, reclaimable size).
2. On `--apply`, ask for confirmation (unless `-y`), execute deletion, then print a summary.

## Scope

- Any Nexus **raw hosted** repository (default: `raw-installers-hosted`).
- Components with a semantic-version path segment (`1.2.3`, `v1.2.3`, `1.2.3-beta.1`, etc.) anywhere in their path.
- Safe by default: dry-run unless `--apply` is passed.

## Prerequisites

- `bash` (4+ required, for associative arrays)
- `curl`
- `python3`
- Nexus credentials with delete permission on the target repository

## Configuration

| Variable/Flag        | Description                                     | Default                     |
| --------------------- | ------------------------------------------------ | ---------------------------- |
| `--nexus-base-url`    | Nexus API base URL                                | `http://198.51.100.155:8081`   |
| `--repository`        | Nexus raw hosted repository name                  | `raw-installers-hosted`      |
| `--keep`               | Versions to keep per package+platform group       | `2`                           |
| `--min-size-bytes`     | Only report/delete groups at or above this size   | `0` (all)                     |
| `NEXUS_USERNAME`/`NEXUS_PASSWORD` | Nexus credentials (required)          | unset                         |

## Run / Usage

```bash
# Dry-run report (default)
NEXUS_USERNAME=admin NEXUS_PASSWORD=*** ./nexus-raw-retention.sh --keep 2

# Actually delete, non-interactive
NEXUS_USERNAME=admin NEXUS_PASSWORD=*** ./nexus-raw-retention.sh --keep 2 --apply -y
```

## Validation / Verification

- Always run without `--apply` first and review the per-group report before deleting anything.
- After a real `--apply` run, Nexus's own scheduled blob-cleanup task reclaims the underlying disk space on its own schedule; this script only deletes component metadata via the Nexus REST API.

## Troubleshooting

- `401`/`403` from Nexus: check `NEXUS_USERNAME`/`NEXUS_PASSWORD` and that the account has delete permission on the target repository.
- A group's versions don't sort as expected: this script only understands a leading `MAJOR.MINOR.PATCH` numeric triple for ordering; pre-release/build-metadata suffixes are ignored for sort purposes.

## Change Log
- 2026-09-19: Created during the Phase 16 platform-disk-exhaustion investigation (see the nikplus-sepidar-integration-incident-roadmap) after finding the platform Nexus's `raw-installers-hosted` repository keeping every version of packaged Windows service builds forever (e.g. 107 versions of `corevia-sync`, 155 of the public installer).

## Ownership
- Owner: Platform Engineering
