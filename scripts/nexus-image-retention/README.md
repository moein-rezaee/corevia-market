# Nexus Internal Image Retention

[English](./README.md) | [فارسی](./README.fa.md)

## Purpose

This script keeps only the latest semantic-version image tags for internal services in Nexus Docker registry and removes older manifests.

Execution flow is two-phase:

1. Build and print a pre-delete report (keep/delete candidates per image).
2. Ask for confirmation, execute deletion, then print a post-execution report.

## Scope

- Internal service images hosted in Nexus Docker registry.
- Semantic version tags (for example `1.2.3`, `v1.2.3`, `1.2.3-rc.1`).
- Safe operation with preview mode (`--dry-run`).

## Prerequisites

- `bash` (4+ recommended)
- `curl`
- `jq`
- Network access to Nexus Docker registry
- Nexus credentials with delete permission (when auth is enabled)

## Configuration

The script supports both flags and environment variables.

| Variable             | Description                                | Default                       |
| -------------------- | ------------------------------------------ | ----------------------------- |
| `NEXUS_BASE_URL`     | Nexus API/UI base URL                      | `http://nexus.example.invalid:8081` |
| `NEXUS_REGISTRY_URL` | Nexus Docker registry URL                  | `http://nexus.example.invalid:8083`    |
| `NEXUS_REPOSITORY`   | Nexus repository name (metadata)           | `docker-hosted`               |
| `KEEP_COUNT`         | Number of latest semantic versions to keep | `2`                           |
| `IMAGES_CSV`         | Comma-separated image names                | internal services list        |
| `NEXUS_USERNAME`     | Nexus username (optional)                  | unset                         |
| `NEXUS_PASSWORD`     | Nexus password (optional)                  | unset                         |

| Variable | Description | Default |
|---|---|---|
| `NEXUS_BASE_URL` | Nexus API/UI base URL | `http://nexus.example.invalid:8081` |
| `NEXUS_REGISTRY_URL` | Nexus Docker registry URL | `http://nexus.example.invalid:8083` |
| `NEXUS_REPOSITORY` | Nexus repository name (metadata) | `docker-hosted` |
| `KEEP_COUNT` | Number of latest semantic versions to keep | `2` |
| `IMAGES_CSV` | Comma-separated image names | internal services list |
| `NEXUS_USERNAME` | Nexus username (required) | unset |
| `NEXUS_PASSWORD` | Nexus password (required) | unset |

Default internal images:

- `identity-service`
- `otp-service`
- `notification-service`
- `customer-service`
- `catalog-service`
- `basket-service`
- `order-service`
- `invoice-service`
- `payment-service`
- `gateway`
- `sepidar-gateway`

## Run / Usage

```bash
cd scripts/nexus-image-retention
chmod +x nexus-image-retention.sh
```

Preview only:

```bash
./nexus-image-retention.sh --dry-run
```

Keep only latest 2 versions for all internal images:

```bash
NEXUS_USERNAME=admin NEXUS_PASSWORD="$NEXUS_PASSWORD" \
./nexus-image-retention.sh --all-internal -y
```

Process selected images:

```bash
./nexus-image-retention.sh \
  --images "basket-service,order-service,payment-service" \
  --keep 2 \
  --dry-run
```

Show help:

```bash
./nexus-image-retention.sh --help
```

## CLI Options

| Option                 | Description                          |
| ---------------------- | ------------------------------------ |
| `--nexus-base-url URL` | Set Nexus base URL                   |
| `--registry-url URL`   | Set Nexus registry URL               |
| `--repository NAME`    | Set Nexus repository name            |
| `--keep N`             | Keep latest N semantic version tags  |
| `--images CSV`         | Comma-separated image names          |
| `--all-internal`       | Use the built-in internal image list |
| `--skip-confirm`       | Skip destructive confirmation        |
| `-y, --yes`            | Non-interactive mode                 |
| `-d, --dry-run`        | Preview mode (no delete)             |
| `-v, --verbose`        | Verbose output                       |
| `-h, --help`           | Help message                         |

## Validation / Verification

- Start with `--dry-run` and verify:
  - keep list is correct,
  - delete list is expected,
  - no non-semver tags are deleted.
- Verify pre-delete report includes:
  - per-image keep tags,
  - per-image delete candidates,
  - total delete candidate count.
- Verify post-execution report includes:
  - deleted tags,
  - not-deleted tags with reason (for example dry-run, digest-not-found, delete-failed),
  - current semantic tags after execution.
- Then run without `--dry-run` for actual cleanup.

## Troubleshooting

- `401` or `403`:
  - verify `NEXUS_USERNAME` / `NEXUS_PASSWORD`,
  - verify delete permission on the Docker repository.
- `404` on delete:
  - verify image/tag exists,
  - verify registry URL and repository path.
- `manifest digest not found`:
  - retry with `--verbose`,
  - ensure tag points to a standard Docker manifest.

## Change Log

- 2026-02-24:
  - Added `nexus-image-retention.sh` to keep only latest semantic versions for internal service images.
  - Added dry-run and safety confirmation flow.
  - Added explicit pre-delete and post-execution reporting for deletion visibility and auditing.

## Ownership

- Owner: Platform Engineering
