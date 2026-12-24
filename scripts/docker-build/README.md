# 🐳 Docker Build Tool

[English](./README.md) | [فارسی](./README.fa.md)

Build and push OnlineShop microservice Docker images to a private registry.

## Prerequisites

- Docker installed and running
- Access to the canonical private Nexus registry `nexus.example.invalid:8083`
- Bash 3.2+ (default on macOS/Linux)
- Runtime Nexus credentials in `NEXUS_USER` and `NEXUS_PASSWORD`

## Quick Start

```bash
# Make executable
chmod +x build.sh

# Build and push all services (version from .env)
./build.sh

# Build specific service
./build.sh identity-service

# Build with fixed tag (override .env version)
./build.sh --tag v1.0.0
```

## Options

| Option             | Description                            |
| ------------------ | -------------------------------------- |
| `-h, --help`       | Show help message                      |
| `-l, --list`       | List available services with versions  |
| `-d, --dry-run`    | Show commands without executing        |
| `-b, --build-only` | Build images without pushing           |
| `-p, --push-only`  | Push existing images without building  |
| `-v, --verbose`    | Show detailed docker output            |
| `-t, --tag TAG`    | Set fixed tag (overrides .env version) |
| `-r, --registry R` | Set registry address                   |
| `--platform PLAT`  | Target platform (default: linux/amd64) |
| `-c, --cleanup`    | Cleanup existing images before build   |
| `--cleanup-cache`  | Clear Docker build cache               |
| `-y, --yes`        | Answer yes to all prompts              |

## Environment Variables

| Variable | Description | Default |
|----------|-------------|---------|
| `REGISTRY` | Registry address | `nexus.example.invalid:8083` |
| `TAG` | Image tag | `latest` |
| `PLATFORM` | Target platform | `linux/amd64` |
| `NUGET_SOURCE` | NuGet source URL | `http://nexus.example.invalid:8081/repository/nuget-group/index.json` |
| `DOCKER_REGISTRY` | Base image registry for `FROM` (defaults to `REGISTRY`) | `nexus.example.invalid:8083` |
| `NEXUS_USER` | Nexus username for private NuGet restore | required |
| `NEXUS_PASSWORD` | Nexus password for private NuGet restore | required |

## Services

| Service              | Port | Dockerfile                                               |
| -------------------- | ---- | -------------------------------------------------------- |
| identity-service     | 5270 | `IdentityService/IdentityService.Api/Dockerfile`         |
| otp-service          | 5254 | `OTPService/OTPService.Api/Dockerfile`                   |
| notification-service | 5260 | `NotificationService/NotificationService.Api/Dockerfile` |
| customer-service     | 5265 | `CustomerService/CustomerService.Api/Dockerfile`         |
| catalog-service      | 5267 | `CatalogService/CatalogService.Api/Dockerfile`           |
| basket-service       | 5269 | `BasketService/BasketService.Api/Dockerfile`             |
| order-service        | 5271 | `OrderService/OrderService.Api/Dockerfile`               |
| invoice-service      | 5272 | `InvoiceService/InvoiceService.Api/Dockerfile`           |
| payment-service      | 5273 | `PaymentService/PaymentService.Api/Dockerfile`           |
| gateway              | 5280 | `Gateway/Gateway.Api/Dockerfile`                         |
| sepidar-gateway      | 5090 | `SepidarGateway/SepidarGateway.Api/Dockerfile`           |

## Examples

```bash
# Dry-run (test without execution)
./build.sh --dry-run

# Build specific services
./build.sh identity-service gateway customer-service

# Build only (no push)
./build.sh --build-only

# Build for ARM64 architecture
./build.sh --platform linux/arm64

# Use custom registry
REGISTRY=myregistry.io ./build.sh

# Use Iranian NuGet mirror
NUGET_SOURCE=https://nuget.arvancloud.ir/v3/index.json ./build.sh

# Private restore credentials are runtime-only; they are passed to BuildKit
# as an ephemeral secret and are never read from the tracked NuGet.config.
NEXUS_USER=admin NEXUS_PASSWORD="$NEXUS_PASSWORD" ./build.sh identity-service

# Full cleanup and build (non-interactive)
./build.sh --cleanup --cleanup-cache -y
```

## Output Example

```
╔══════════════════════════════════════════════════════════════════════════════╗
║                       OnlineShop - Docker Build Tool                         ║
╚══════════════════════════════════════════════════════════════════════════════╝

⚙️ Configuration:
   ├─ Registry:    nexus.example.invalid:8083
   ├─ Tag:         auto (from .env)
   ├─ Platform:    linux/amd64
   └─ Project:     /path/to/OnlineShop

🐳 Processing: identity-service
   ────────────────────────────────────────
   🔨 Building identity-service:v1.0.0 [linux/amd64]
   ✅ Built identity-service:v1.0.0 in 2m 34s
   🚀 Pushing identity-service:v1.0.0...
   ✅ Pushed identity-service:v1.0.0 in 45s

╔══════════════════════════════════════════════════════════════════════════════╗
║                              Build Summary                                   ║
╚══════════════════════════════════════════════════════════════════════════════╝

   SERVICE              STATUS       DURATION
   ────────────────────────────────────────────────────
   identity-service     ✓ Success   3m 19s

   🕐 Total time: 3m 19s
   ⭐ Success: 1  ❌ Failed: 0  Skipped: 0
```

## License

MIT License - See [LICENSE](.../LICENSE) for details.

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

- 2026-09-22: Removed the `woosync-service` row from the supported service table; `WooSyncService` was removed entirely from the monorepo and migrated to `corevia-sync` as a Woo provider.
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership

- Owner: Platform Engineering
