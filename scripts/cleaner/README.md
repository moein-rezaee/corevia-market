[فارسی](./README.fa.md)

# OnlineShop Cleaner & Monitor


Safe Docker cleanup and lightweight health/resource monitoring for server operations.

## Features

- Manual cleanup run (`once`)
- Monitoring-only run (`monitor`)
- Periodic background mode (`start`, `stop`, `status`)
- Automatic running-state detection before starting
- Optional stop flow when already running
- Progress logs and runtime status output
- Optional aggressive and volume cleanup flags
- Optional full unused BuildKit cache pruning
- Optional safe host cleanup for workspace temp build artifacts, nginx access/error logs, and apt package cache
- Configurable thresholds and retention windows

## Script

- `cleaner.sh`
- `remote-cleaner.sh` (run `cleaner.sh` on remote server from local machine)

## Prerequisites

- Linux server with Docker
- `bash`, `docker`, `df`, `free`, `awk`, `grep`, `sed`
- `find`, `du`, `rm`

## Usage

```bash
chmod +x cleaner.sh
chmod +x remote-cleaner.sh

# One full cycle: monitor + cleanup
./cleaner.sh once

# Monitor only
./cleaner.sh monitor

# Start periodic mode (every 30 minutes)
./cleaner.sh start --interval 1800

# Show status and last logs
./cleaner.sh status

# Stop periodic mode
./cleaner.sh stop
```

## Run From Local (Execute On Server)

```bash
# Default target: 198.51.100.155 (ubuntu)
./remote-cleaner.sh status

# Start periodic mode on server
./remote-cleaner.sh start --interval 900 --max-disk-percent 88

# One cleanup cycle on server
./remote-cleaner.sh once

# Stop periodic mode on server
./remote-cleaner.sh stop
```

You can override SSH settings:

```bash
./remote-cleaner.sh -s onlineshop-prod -u ubuntu -k ~/.ssh/ar-online-shop-privatekey.pem status
```

## Common Options

```bash
--interval <sec>
--image-retain-hours <hours>
--build-cache-retain-hours <hours>
--container-retain-hours <hours>
--network-retain-hours <hours>
--max-disk-percent <n>
--max-mem-percent <n>
--max-swap-percent <n>
--workspace-dir <path>
--tmp-retain-hours <hours>
--builder-prune-all
--prune-volumes
--aggressive
--host-cleanup
--clean-workspace-tmp
--truncate-nginx-logs
--apt-clean
--dry-run
```

## Safe Defaults

- Keeps recent assets by default:
  - images: 168h
  - build cache: 72h
  - stopped containers: 24h
  - unused networks: 168h
- Does **not** prune volumes unless `--prune-volumes` is explicitly set.
- Does **not** run aggressive image prune unless `--aggressive` is explicitly set.
- Does **not** prune all unused BuildKit cache unless `--builder-prune-all` is explicitly set.
- Does **not** clean host files unless one of the host cleanup flags is explicitly set.
- `--host-cleanup` is a bundle for `--clean-workspace-tmp`, `--truncate-nginx-logs`, and `--apt-clean`.
- `--workspace-dir` defaults to the repository workspace that contains `scripts/cleaner`; override with `CLEANER_WORKSPACE_DIR` or the flag when running from another location.

## Host Cleanup Scope

Host cleanup is intentionally narrow:

- `--clean-workspace-tmp` removes old top-level `workspace/tmp` build artifacts and patch/tmp files only.
- `--truncate-nginx-logs` truncates `workspace/infrastructure/nginx/logs/access.log` and `error.log`.
- `--apt-clean` runs `apt-get clean` to clear package cache when the process is root or passwordless sudo is available; otherwise it logs a warning and skips that step.

It does not remove service data directories, Docker volumes, database files, Nexus blob data, GitLab data, or MinIO data.

## Runtime Files

- PID: `scripts/cleaner/logs/cleaner.pid`
- Log: `scripts/cleaner/logs/cleaner.log`

## Example Server Setup

```bash
cd /path/to/OnlineShop/scripts/cleaner
./cleaner.sh start --interval 900 --max-disk-percent 88 --max-mem-percent 90
./cleaner.sh status
```

## One-Time Space Recovery Example

```bash
./cleaner.sh once \
  --builder-prune-all \
  --build-cache-retain-hours 0 \
  --image-retain-hours 0 \
  --container-retain-hours 0 \
  --network-retain-hours 0 \
  --aggressive \
  --host-cleanup
```
## Purpose
This document exists to provide actionable, up-to-date guidance for this component.

## Scope
This document covers operational usage, maintenance expectations, and integration boundaries.

## Prerequisites
- Required runtime dependencies are installed.
- Required environment values are configured.
- Required access permissions are available.

## Configuration
- Keep runtime-sensitive values in real/main environment files.
- Keep version values synchronized between project version source and main environment.

## Run / Usage
- Follow the commands and workflows already documented in this file.
- Use repository scripts where available.

## Validation / Verification
- Validate behavior with existing test/health-check commands.
- Validate docs quality with: `scripts/docs/audit.sh`.

## Troubleshooting
- Check service logs and recent config/version changes.
- Re-verify main environment values before rollback decisions.

## Change Log
- 2026-04-28: Added opt-in full BuildKit cache cleanup and safe host cleanup flags; workspace cleanup now defaults to the containing repository and apt cache cleanup skips safely without sudo.
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership
- Owner: Platform Engineering
