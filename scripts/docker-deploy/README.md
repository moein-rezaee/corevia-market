[فارسی](./README.fa.md)

# 🚀 Docker Deploy Tool

Deploy OnlineShop microservices to a remote Docker Compose environment using local or remote compose sources, with intelligent dependency resolution, health checks, and rollback capabilities.

## Prerequisites

- Bash 4.0+
- Docker Compose v2
- SSH access to remote server (for remote deployments)
- `jq` for JSON parsing
- `curl` for health checks

### For Remote Deployments

- SSH key configured in `~/.ssh/config`
- Access to server `198.51.100.155` with user `ubuntu`
- Docker and Docker Compose installed on remote server

### For Local Source Mode

- Project directory accessible
- No local Docker required (deploys on remote server)

## Quick Start

```bash
# Make executable
chmod +x deploy.sh

# Deploy all services (interactive mode selection)
./deploy.sh --all

# Deploy specific services
./deploy.sh catalog-service basket-service order-service

# Deploy using remote compose files on server (skip mode selection)
./deploy.sh --all --remote

# Deploy using local compose files (sync to server)
./deploy.sh --all --local

# Dry-run to see deployment plan
./deploy.sh --all --dry-run
```

## Options

| Option | Description |
|--------|-------------|
| `-h, --help` | Show help message |
| `-l, --list` | List available services with current status |
| `-d, --dry-run` | Show deployment plan without executing |
| `-v, --verbose` | Show detailed output |
| `-y, --yes` | Non-interactive mode (answer yes to all prompts) |
| `-s, --server HOST` | Server address (default: 198.51.100.155) |
| `-u, --user USER` | SSH user (default: ubuntu) |
| `-k, --key PATH` | SSH key path (default: ~/.ssh/ar-online-shop-privatekey.pem) |
| `-r, --registry REG` | Registry address (default: nexus.example.invalid:8083) |
| `--all` | Deploy all services |
| `--local` | Sync local compose files and deploy on remote server (default) |
| `--remote` | Deploy using compose files already on remote server |
| `--cleanup` | Remove old images after deployment |
| `--no-backup` | Skip backup creation |
| `--wait-healthy` | Wait for health checks (default: disabled) |
| `--timeout SECONDS` | Health check timeout (default: 60) |
| `--rollback` | Rollback to previous deployment |
| `--no-logs` | Don't collect service logs after deployment |
| `--force` | Force deployment even if images are the same |
| `--parallel` | Deploy independent services in parallel (default: enabled) |
| `--sequential` | Deploy all services sequentially |

## Environment Variables

| Variable | Description | Default |
|----------|-------------|---------|
| `DEPLOY_SERVER` | Target server address | `198.51.100.155` |
| `DEPLOY_USER` | SSH user | `ubuntu` |
| `DEPLOY_SSH_KEY` | SSH key path | `~/.ssh/ar-online-shop-privatekey.pem` |
| `DEPLOY_REGISTRY` | Docker registry | `nexus.example.invalid:8083` |
| `DEPLOY_MODE` | Compose source: `local` or `remote` | `local` |
| `DEPLOY_COMPOSE_DIR` | Remote compose directory (local mode defaults to `/home/<user>/onlineshop` when unset) | `/opt/onlineshop` |
| `DEPLOY_LOG_DIR` | Log directory | `./logs` (local) or `/var/log/onlineshop` (remote) |

## Services

| Service              | Port | Dependencies                                        |
| -------------------- | ---- | --------------------------------------------------- |
| identity-service     | 5270 | None                                                |
| otp-service          | 5254 | identity-service                                    |
| notification-service | 5260 | None                                                |
| customer-service     | 5265 | identity-service, sepidar-gateway                   |
| catalog-service      | 5267 | identity-service, sepidar-gateway                   |
| basket-service       | 5269 | identity-service, catalog-service, customer-service |
| order-service        | 5271 | identity-service, customer-service, sepidar-gateway |
| invoice-service      | 5272 | identity-service, order-service, sepidar-gateway    |
| payment-service      | 5273 | identity-service, basket-service, order-service     |
| gateway              | 5280 | All backend services                                |
| sepidar-gateway      | 5090 | identity-service                                    |

## Deployment Modes

### Local Source Mode (Default)

Syncs local compose files to the remote server, then deploys there.

```bash
./deploy.sh --all --local
```

By default, local mode syncs to `/home/<user>/onlineshop` unless `DEPLOY_COMPOSE_DIR` is set.

**Use cases:**

- Keep server deployments aligned with local compose changes
- Single source of truth in your local repo
- Fast config iteration without manual sync

### Remote Source Mode

Deploys using compose files already on the remote server.

```bash
./deploy.sh --all --remote
```

**Use cases:**

- Production deployments using server-side configs
- Staging environments managed on the server
- No local compose changes required

**Note:** On first run without `--local` or `--remote`, the script will ask you to choose.

## Deployment Flow

### Phase 1: Preparation

1. Parse command-line arguments
2. Detect compose source mode (local/remote)
3. Load service definitions and versions
4. Build dependency graph
5. Determine deployment order
6. Verify images exist in registry

### Phase 2: Pre-Deployment

1. Create backup of current state (last 2 backups kept)
2. Show deployment plan
3. Request user confirmation (unless `-y` flag)

### Phase 3: Deployment

1. **Sequential for dependent services:**
   - Stop service
   - Remove old container
   - Pull new image from registry
   - Start service
   - Collect logs (100 lines)

2. **Parallel for independent services:**
   - Group services with no dependencies
   - Deploy simultaneously
   - Wait for all to complete

### Phase 4: Verification

1. Check container status
2. Verify image tags match expected versions
3. Display deployment summary
4. Save deployment logs

### Phase 5: Rollback (if needed)

1. Use `--rollback` to restore previous state
2. Load last backup
3. Redeploy with old configuration

## Dependency Resolution

The script automatically determines deployment order based on service dependencies:

```
Layer 0 (No dependencies):
  ├─ identity-service
  ├─ notification-service
  └─ sepidar-gateway (depends on identity, but parallel if identity running)

Layer 1 (Depends on Layer 0):
  ├─ otp-service
  ├─ customer-service
  └─ catalog-service

Layer 2 (Depends on Layer 1):
  ├─ basket-service
  ├─ order-service
  └─ payment-service

Layer 3 (Depends on Layer 2):
  ├─ invoice-service
  └─ gateway
```

**Parallel Deployment:**

- Services in the same layer deploy in parallel (if `--parallel` enabled)
- Reduces total deployment time
- Can be disabled with `--sequential` flag

## Examples

### Example 1: Deploy All Services (Interactive)

```bash
./deploy.sh --all
```

**Output:**

```
╔══════════════════════════════════════════════════════════════════╗
║              OnlineShop - Docker Deploy Tool                     ║
╚══════════════════════════════════════════════════════════════════╝

🔍 Deployment Mode Selection:
   [1] Local  - Sync local compose files and deploy on remote server
   [2] Remote - Use remote compose files on server (198.51.100.155)

Select mode [1-2]: 1

⚙️ Configuration:
   ├─ Source:      local
   ├─ Target:      remote
   ├─ Server:      ubuntu@198.51.100.155
   ├─ Registry:    nexus.example.invalid:8083
   └─ Services:    11 services (all)

📋 Deployment Plan:
   Layer 0 (Parallel): identity-service, notification-service
   Layer 1 (Parallel): otp-service, customer-service, catalog-service
   Layer 2 (Parallel): basket-service, order-service, payment-service
   Layer 3 (Sequential): invoice-service, gateway

Continue? [y/N]: y
```

### Example 2: Deploy Specific Services

```bash
./deploy.sh catalog-service basket-service order-service
```

Only deploys the specified services and their dependencies.

### Example 3: Remote Deployment with Cleanup

```bash
./deploy.sh --all --remote --cleanup -y
```

Deploys to remote server, removes old images, non-interactive.

### Example 4: Dry-Run Before Deployment

```bash
./deploy.sh --all --dry-run
```

Shows what would happen without actually deploying.

### Example 5: Deploy with Health Checks

```bash
./deploy.sh catalog-service --wait-healthy --timeout 120
```

Waits up to 120 seconds for health endpoint to respond.

### Example 6: Rollback to Previous State

```bash
./deploy.sh --rollback
```

Restores the previous deployment state.

### Example 7: Force Deployment

```bash
./deploy.sh catalog-service --force
```

Forces deployment even if image version hasn't changed.

## Backup Management

### Automatic Backups

- Created before every deployment
- Stores last **2 backups only** (older backups auto-deleted)
- Backup format: `backup-YYYYMMDD-HHMMSS.tar.gz`

### Backup Contents

- Docker Compose configuration
- Container states
- Image tags
- Environment variables

### Manual Backup

```bash
# Backups are automatic, but you can trigger rollback
./deploy.sh --rollback
```

### Backup Location

- **Local mode:** `./backups/`
- **Remote mode:** `/opt/onlineshop/backups/`

## Log Collection

After deployment, logs are collected for each service:

### Log Format

- **100 lines** per service
- Saved to separate files
- Timestamped filenames

### Log Location

- **Local mode:** `./logs/deploy-YYYYMMDD-HHMMSS/<service>.log`
- **Remote mode:** `/var/log/onlineshop/deploy-YYYYMMDD-HHMMSS/<service>.log`

### View Logs

```bash
# Local
cat ./logs/deploy-20251221-193045/catalog-service.log

# Remote
ssh ubuntu@198.51.100.155 "cat /var/log/onlineshop/deploy-20251221-193045/catalog-service.log"
```

## Image Verification

Before deployment, the script verifies images exist in registry:

```bash
# Check if image exists
docker manifest inspect nexus.example.invalid:8083/catalog-service:v1.1.0
```

**If image not found:**

- ❌ Deployment stops
- 🔄 Rollback triggered (if already started)
- 💡 Error message with missing image details

## Troubleshooting

### Common Issues

| Issue                       | Solution                                                                    |
| --------------------------- | --------------------------------------------------------------------------- |
| Permission denied (SSH)     | Check SSH key permissions: `chmod 600 ~/.ssh/ar-online-shop-privatekey.pem` |
| Image not found in registry | Build and push image first: `cd ../docker-build && ./build.sh <service>`    |
| Container won't start       | Check logs: `docker compose logs <service>`                                 |
| Health check timeout        | Increase timeout: `--timeout 120`                                           |
| Deployment stuck            | Kill and retry: `docker compose down <service>` then redeploy               |
| Rollback fails              | Manually restore: `docker compose -f backups/backup-*.yml up -d`            |

### Debug Mode

Enable verbose output:

```bash
./deploy.sh --all --verbose
```

Shows:

- Detailed Docker commands
- SSH command output
- Registry communication
- Dependency resolution steps

### Check Current Status

List running services:

```bash
./deploy.sh --list
```

Shows:

- Service name
- Current version
- Container status
- Uptime

## Safety Features

### 1. Pre-Deployment Validation

- ✅ Verify images exist in registry
- ✅ Check SSH connectivity (remote mode)
- ✅ Validate Docker daemon running
- ✅ Confirm sufficient disk space

### 2. Automatic Backups

- ✅ Backup before every deployment
- ✅ Keep last 2 backups
- ✅ Auto-cleanup old backups

### 3. Dependency Resolution

- ✅ Deploy in correct order
- ✅ Prevent dependency conflicts
- ✅ Skip services with unmet dependencies

### 4. Rollback Capability

- ✅ One-command rollback
- ✅ Restore previous state
- ✅ Preserve data volumes

### 5. Error Handling

- ✅ Stop on first error
- ✅ Clear error messages
- ✅ Cleanup on failure

## Best Practices

### 1. Always Dry-Run First

```bash
./deploy.sh --all --dry-run
```

### 2. Deploy to Staging Before Production

```bash
# Staging
./deploy.sh --all --remote -s staging.example.com

# Production (after verification)
./deploy.sh --all --remote
```

### 3. Monitor Logs After Deployment

```bash
./deploy.sh catalog-service
cat ./logs/deploy-*/catalog-service.log
```

### 4. Use Version Tags

Ensure `.env` files have correct version numbers before deploying.

### 5. Keep Backups

Don't use `--no-backup` in production environments.

## Integration with CI/CD

### GitHub Actions Example

```yaml
- name: Deploy to Production
  run: |
    cd scripts/docker-deploy
    ./deploy.sh --all --remote --yes
```

### GitLab CI Example

```yaml
deploy:
  script:
    - cd scripts/docker-deploy
    - ./deploy.sh --all --remote --yes
  only:
    - main
```

## Output Example

```
╔══════════════════════════════════════════════════════════════════╗
║              OnlineShop - Docker Deploy Tool                     ║
╚══════════════════════════════════════════════════════════════════╝

⚙️ Configuration:
   ├─ Mode:        Local
   ├─ Registry:    nexus.example.invalid:8083
   ├─ Services:    3 services
   └─ Parallel:    Enabled

📋 Deployment Plan:
   ┌────────────────────────────────────────────────────────────┐
   │ SERVICE           CURRENT      NEW          ACTION         │
   ├────────────────────────────────────────────────────────────┤
   │ catalog-service   v1.0.10      v1.1.0       Update         │
   │ basket-service    v1.0.26      v1.1.0       Update         │
   │ order-service     v1.0.17      v1.1.0       Update         │
   └────────────────────────────────────────────────────────────┘

   Deployment Order (by layer):
   └─ Layer 1: catalog-service (parallel)
   └─ Layer 2: basket-service, order-service (parallel)

🔍 Pre-deployment Verification:
   ✅ Docker daemon running
   ✅ Registry accessible
   ✅ Image catalog-service:v1.1.0 found
   ✅ Image basket-service:v1.1.0 found
   ✅ Image order-service:v1.1.0 found

🛡️ Creating backup...
   ✅ Backup created: backup-20251221-193045
   ℹ️  Keeping last 2 backups, removed: backup-20251219-120000

⚠️  Ready to deploy 3 services. Continue? [y/N]: y

🚀 Deploying Layer 1 (1 service, parallel)...

🐳 [1/3] catalog-service
   ────────────────────────────────────────
   ⏸️  Stopping catalog-service...
   ✅ Stopped in 2s
   🗑️  Removing container...
   ✅ Removed
   📥 Pulling nexus.example.invalid:8083/catalog-service:v1.1.0...
   ✅ Pulled in 8s
   🚀 Starting catalog-service...
   ✅ Started in 3s
   📝 Collecting logs (100 lines)...
   ✅ Logs saved to ./logs/deploy-20251221-193045/catalog-service.log

🚀 Deploying Layer 2 (2 services, parallel)...

🐳 [2/3] basket-service | [3/3] order-service
   ────────────────────────────────────────
   ⏸️  Stopping services...
   ✅ Both stopped in 3s
   🗑️  Removing containers...
   ✅ Both removed
   📥 Pulling images...
   ✅ Both pulled in 10s
   🚀 Starting services...
   ✅ Both started in 5s
   📝 Collecting logs...
   ✅ All logs saved

╔══════════════════════════════════════════════════════════════════╗
║                      Deployment Summary                          ║
╚══════════════════════════════════════════════════════════════════╝

   SERVICE            STATUS       VERSION      DURATION
   ──────────────────────────────────────────────────────────
   catalog-service    ✓ Success   v1.1.0       13s
   basket-service     ✓ Success   v1.1.0       18s (parallel)
   order-service      ✓ Success   v1.1.0       18s (parallel)

   🕐 Total time: 31s (saved 5s with parallel deployment)
   ⭐ Success: 3  ❌ Failed: 0

   💾 Backup: backup-20251221-193045
   📂 Logs:   ./logs/deploy-20251221-193045/

✅ Deployment completed successfully!
```

## License

MIT License - See [LICENSE](.../LICENSE) for details.

---

**Questions?** Check the [main scripts README](../README.md) or open an issue.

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
- 2026-05-01: [Historical] Updated deploy defaults to the then-live runtime (`DEPLOY_SERVER=198.51.100.155`, `DEPLOY_REGISTRY=198.51.100.155:8082`) and aligned examples/options with those values. The active registry default is now `nexus.example.invalid:8083`.
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership

- Owner: Platform Engineering
