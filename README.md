[فارسی](./README.fa.md)

# OnlineShop — Microservices Monorepo (DotNet 9)

- Redis: `REDIS_HOST`, `REDIS_PORT`, `REDIS_USERNAME?`, `REDIS_PASSWORD?`
- Cache Encryption: `CACHE_ENCRYPTION_KEY`
- JWT (Identity): `JWT_SECRET`
- Postgres (Identity): `POSTGRES_HOST|PORT|DB|USER|PASSWORD`
- MinIO: `MINIO_ROOT_USER`, `MINIO_ROOT_PASSWORD`, `MINIO_SERVER_URL`, `MINIO_CONSOLE_URL`
- pgAdmin: `PGADMIN_DEFAULT_EMAIL`, `PGADMIN_DEFAULT_PASSWORD`, `PGADMIN_LISTEN_PORT`

- CatalogService paged product responses resolve cold-cache MinIO media so storefront cards stay aligned with product details.
- OrderService verifies an explicitly supplied upstream `ProductCode` through Catalog before customer/quotation writes, preventing unresolved raw SKUs from reaching Sepidar item references.


  - Redis: `REDIS_HOST`, `REDIS_PORT`, `REDIS_USERNAME?`, `REDIS_PASSWORD?`
  - Cache Encryption: `CACHE_ENCRYPTION_KEY`
  - JWT (Identity): `JWT_SECRET`
  - Postgres (Identity): `POSTGRES_HOST|PORT|DB|USER|PASSWORD`
  - MinIO: `MINIO_ROOT_USER`, `MINIO_ROOT_PASSWORD`, `MINIO_SERVER_URL`, `MINIO_CONSOLE_URL`
  - pgAdmin: `PGADMIN_DEFAULT_EMAIL`, `PGADMIN_DEFAULT_PASSWORD`, `PGADMIN_LISTEN_PORT`

|-------|---------|-------|------|
| Gateway | [README.md](Gateway/README.md) | [README.fa.md](Gateway/README.fa.md) | 5280 |
| IdentityService | [README.md](IdentityService/README.md) | [README.fa.md](IdentityService/README.fa.md) | 5270 |
| OTPService | [README.md](OTPService/README.md) | [README.fa.md](OTPService/README.fa.md) | 5254 |
| NotificationService | [README.md](NotificationService/README.md) | [README.fa.md](NotificationService/README.fa.md) | 5260 |
| CustomerService | [README.md](CustomerService/README.md) | [README.fa.md](CustomerService/README.fa.md) | 5265 |
| CatalogService | [README.md](CatalogService/README.md) | [README.fa.md](CatalogService/README.fa.md) | 5267 |
| BasketService | [README.md](BasketService/README.md) | [README.fa.md](BasketService/README.fa.md) | 5269 |
| OrderService | [README.md](OrderService/README.md) | [README.fa.md](OrderService/README.fa.md) | 5271 |
| InvoiceService | [README.md](InvoiceService/README.md) | [README.fa.md](InvoiceService/README.fa.md) | 5272 |
| PaymentService | [README.md](https://gitlab.example.invalid/corevia/payment/-/blob/develop/README.md) | [README.fa.md](https://gitlab.example.invalid/corevia/payment/-/blob/develop/README.fa.md) | 5273 |
| SepidarGateway | [README.md](SepidarGateway/README.md) | [README.md](SepidarGateway/README.md) | 5090 |

## MCP Service Adapters

`IdentityService` is the first Market service with an executable Corevia-standard MCP sibling. Its runtime, four-tool allowlist, security rules, transports, and evidence are documented in [IdentityService MCP](IdentityService/README.md) and [the runtime implementation evidence](IdentityService/docs/specs/mcp-runtime-implementation-evidence.md). Local installations use authenticated stdio/loopback; customer-server installations use authenticated HTTPS or explicitly trusted private networking. A central MCP Gateway is optional future infrastructure, not a current dependency.

## Gateway

- Exposes all services at http://localhost:5280 via Ocelot.
- Per-service Ocelot configs live under each service folder (e.g., IdentityService/ocelot.identity.json).
- Run prebuilt images with root compose: `docker compose up`.
- For a local authenticated build, export the runtime-only NuGet secret before building:
  ```bash
  export NEXUS_USER='<NEXUS_USER>'
  export NEXUS_PASSWORD='<NEXUS_PASSWORD>'
  export NUGET_CONFIG="$(sh .ci/create-nuget-config.sh)"
  docker compose up --build
  ```

## Contributing

**Before you commit code**, read [CONTRIBUTING.md](./CONTRIBUTING.md) ([فارسی](./CONTRIBUTING.fa.md)) for:

- ✅ Mandatory version bump when code changes
- ✅ Documentation update requirements (EN + FA pair)
- ✅ How to set up pre-commit hooks
- ✅ Git workflow and commit message format
- ✅ CI/CD validation stages you will encounter

**Quick start**: `bash scripts/setup-git-hooks.sh` to install pre-commit validations.

## Documentation

### Documentation Governance (Mandatory)

- Standard and policy: `docs/standards/DOCUMENTATION_STANDARD.md`
- Persian counterpart: `docs/standards/DOCUMENTATION_STANDARD.fa.md`
- Reusable template: `docs/templates/TECHNICAL_DOCUMENT_TEMPLATE.md`
- Persian template: `docs/templates/TECHNICAL_DOCUMENT_TEMPLATE.fa.md`
- Audit command: `scripts/docs/audit.sh`

### Runtime Config, Secrets, and Discovery Standard (Mandatory)

- Centralized non-sensitive configuration: Consul via `ConfigCenterExtension`.
- Centralized secrets: Vault via `SecretStoreExtension`.
- Service bootstrap merge: `ConfigLoaderExtension`.
- Startup contract: `AddConfigLoaderExtension(...)` must execute before options/options binding.
- Naming contract: Consul keys are slash-separated kebab-case and are mapped to PascalCase section keys in `IConfiguration`.
- Service discovery contract: each running service instance must register in Consul with a working health endpoint.

### Architecture & Design

### Code Standards & Conventions

### Payment System

### Project Management & Planning

### Safety & Guides

### Development

## Shared Extensions

## Frontend (../corevia-nikplus-ui)

```
../corevia-nikplus-ui/
├── components/
├── composables/
│   └── features/
│       ├── auth/        # useAuth
│       ├── cart/        # useCart
│       ├── customer/    # useCustomer
│       ├── order/       # useOrders, useInvoices
│       ├── product/     # useProduct, usePricing
│       └── common/      # useCurrency, useAppNavigation, useLocalStorage, usePersistedState
├── types/
│   ├── models/          # basket.ts, product.ts
│   └── api/             # API response types
└── utils/
    ├── formatting/      # currency.ts
    ├── helpers/         # slug.ts
    ├── routing/         # routes.ts
    └── constants.ts
```

```bash
cd ../corevia-nikplus-ui
npm install
npm run dev     # Development server
npm run build   # Production build
```

## Harbor

- Private registry via Harbor. See ../corevia-legacy/prod/harbor/README.md for setup (dev HTTP on :8082 by default).

## Nexus Registry
- The canonical private Docker registry is `nexus.example.invalid:8083`.
- The canonical private NuGet group is `http://nexus.example.invalid:8081/repository/nuget-group/index.json`.
- The retired `192.0.2.2:8082`, `198.51.100.155:8082`, and `18882` compatibility paths must not be used.

## Image publishing
- Use [`scripts/docker-build/build.sh`](scripts/docker-build/README.md) to build and push service images to Nexus.
- Set `NEXUS_USER` and `NEXUS_PASSWORD` in the runtime environment. The build renders an ephemeral NuGet config and passes it to Docker BuildKit as a secret; credentials are not stored in the tracked `NuGet.config` or image layers.
- Docker Engine must trust the private registry when it is HTTP-only. Example `daemon.json` (Docker Desktop → Settings → Docker Engine):
  ```json
  {
    "builder": {
      "gc": {
        "defaultKeepStorage": "20GB",
        "enabled": true
      }
    },
    "experimental": false,
    "insecure-registries": ["nexus.example.invalid:8083"],
    "registry-mirrors": ["http://nexus.example.invalid:8083"]
  }
  ```
- From Git Bash (Windows) or any bash shell:

  ```bash
  cd /c/MoeinRezaee/OnlineShop      # adjust path as needed

  export NEXUS_USER='admin'
  export NEXUS_PASSWORD='<NEXUS_PASSWORD>'
  export REGISTRY='nexus.example.invalid:8083'

  # Build & push all services
  bash ./scripts/docker-build/build.sh

  # Or build & push only selected services
  bash ./scripts/docker-build/build.sh identity-service
  bash ./scripts/docker-build/build.sh identity-service otp-service
  ```

<!-- ROOT_OPS_BASELINE_2026_02_17 -->

## Operations Update (2026-02-17)

- Backend service compose files are standardized with `restart: always`.
- A server cleaner/monitor stack is available under `scripts/cleaner`.
- You can run cleaner operations from local and execute on server with:
  - `./scripts/cleaner/remote-cleaner.sh status`
  - `./scripts/cleaner/remote-cleaner.sh start --interval 1800`
  - `./scripts/cleaner/remote-cleaner.sh stop`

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

- 2026-10-02: OrderService supports a customer-configured Woo quotation intermediary/share row, allocated with Sepidar's `FMK.spGetNextId` and committed atomically with the quotation.

- 2026-09-22: Removed WooSyncService entirely from this monorepo; it was migrated to the `corevia-sync` repo as a Woo provider, with no replacement planned here. DidarSyncService is now marked deprecated (superseded by the Didar provider in `corevia-sync`) and will be removed from this monorepo in a later cleanup.
- 2026-09-21: Removed RubikaBotService and `shared/RubikaBot` entirely (Phase B1 of the [Market Decomposition Master Roadmap](docs/roadmaps/services/market-decomposition-master-roadmap.md)); no replacement is planned in this monorepo.
- 2026-05-29: OrderService order creation now resolves/creates a customer when `CustomerId` is missing (billing/customer info required).
- 2026-05-29: CustomerService now allows M2M `customer.write` tokens to create real customers (`POST /v1/api/RealCustomer`).
- 2026-02-17: Standard sections normalized by documentation governance automation.
- 2026-08-28: Documented the canonical Nexus endpoints and runtime-only BuildKit secret flow for private NuGet restore.

## Ownership

- Owner: Platform Engineering
