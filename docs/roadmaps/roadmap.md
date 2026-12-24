[فارسی](./roadmap.fa.md)

# Market Roadmap Entrypoint

## Endpoint / Definition of Done
- Agents and CI can discover the canonical Market roadmap through the standard `docs/roadmaps/roadmap.md` path.
- Detailed roadmaps link to `corevia-standards` and their decision logs instead of copying standards.

## Roadmap Links
- Parent: none
- Previous: none
- Next: [Market Payment/Profile Delivery Roadmap](./services/market-payment-profile-delivery-roadmap.md)
- Depends On: [Corevia Standards](http://gitlab.example.invalid/corevia/standards/-/blob/develop/README.md)
- Updates: roadmap discovery

## Purpose
This is a thin entrypoint for the standards validator. Payment, profile, and signup execution details live in the child roadmap.

**Note:** The Payment application's source code and service-level documentation moved to the independent [`corevia-payment`](https://gitlab.example.invalid/corevia/payment) repository (per DEC-018, [decision log](../decisions/payment-service-repo-migration-decision-log.md)). `corevia-market` still deploys and operates its own (nikplus) instance of the service — its own database, config, and Consul/Vault namespace are unaffected — but the CI now pulls a pre-built image from `corevia-payment` instead of building from local source. Only deploy-time config (`PaymentService/{.env,appsettings.json,docker-compose.yml,ocelot.payment.json}`) remains in this repo.

## Scope
- Link to active Market roadmaps.
- Preserve the standard discovery path.

## Prerequisites
- `corevia-standards` is available beside `corevia-market` in the workspace.
- Child roadmaps are planned with `roadmap-phase.execute` before execution.

## Configuration
- Standard metadata lives under `.corevia/`.
- This entrypoint keeps links and discovery only; it does not copy shared rules.

## Run / Usage
- Fast payment, profile, and signup: [market-payment-profile-roadmap.md](./market-payment-profile-roadmap.md)
- Payment/profile MR, merge, test deploy, and delivery: [market-payment-profile-delivery-roadmap.md](./services/market-payment-profile-delivery-roadmap.md)
- Clean communication refactor, ApiExposer, and repo split: [market-module-first-communication-roadmap.md](./services/market-module-first-communication-roadmap.md)
- Identity MCP sibling adapter, security contract, local/server rollout: [identity-service-mcp-roadmap.md](./services/identity-service-mcp-roadmap.md)
- Overall payment platform coordination (business rule + repo/infra/IranTarakonesh provider): [payment-platform-roadmap.md](./payment-platform-roadmap.md)
- Full monorepo decomposition into independent, multi-tenant-ready service repos: [market-decomposition-master-roadmap.md](./services/market-decomposition-master-roadmap.md), tracked against [market-decomposition-status-catalog.md](./services/market-decomposition-status-catalog.md)
- Payment decisions: [market-payment-profile-decision-log.md](../decisions/market-payment-profile-decision-log.md)
- Bringing every .NET service under DotNetArch control, one phase per service with an adjustable checklist: [dotnet-arch-adoption-roadmap.md](./services/dotnet-arch-adoption-roadmap.md), checklist: [dotnet-arch-adoption-checklist.yaml](./services/dotnet-arch-adoption-checklist.yaml)
- Ideal plugin architecture of Sync (minimal core, adapters as Kit plugins, technical-debt closure, multi-tenancy as a separate season): [corevia-sync-plugin-architecture-roadmap.md](./services/corevia-sync-plugin-architecture-roadmap.md), checklist: [corevia-sync-plugin-architecture-checklist.yaml](./services/corevia-sync-plugin-architecture-checklist.yaml)
- Technical debt left by the service migrations, all services: [migration-technical-debt-register.md](./services/migration-technical-debt-register.md)
- Ongoing Nikplus/Sepidar incident (CatalogService/InvoiceService crash loop, SepidarGateway 401): [nikplus-sepidar-integration-incident-roadmap.md](./services/nikplus-sepidar-integration-incident-roadmap.md)

## Validation / Verification
- `ruby ../corevia-standards/validators/corevia-standards/validate.rb --target . --check-repo`

## Troubleshooting
- If a child roadmap is not discoverable, check the link in this file's Run / Usage section and its bilingual pair.
- If the validator rejects a local link, fix the path relative to this folder.

## Change Log
- 2026-09-17: Added the Nikplus/Sepidar incident roadmap (srv-nikplus-155).
- 2026-09-16: Added a note that the Payment application's source moved to the independent `corevia-payment` repo (DEC-018); this repo keeps only its own deploy-time config for the service.
- 2026-06-16: Created the standard roadmap entrypoint.
- 2026-06-16: Added the module-first communication roadmap link.
- 2026-06-18: Added the payment/profile MR/test/deploy delivery roadmap link.
- 2026-08-13: Added the IdentityService MCP sibling-adapter roadmap and security decision boundary.
- 2026-09-14: Added the link to the payment platform master roadmap (`payment-platform-roadmap.md`), which coordinates the payment business-rule roadmap and the PaymentService repo migration/IranTarakonesh provider roadmap.
- 2026-09-21: Added the market decomposition master roadmap and status catalog links.

## Ownership
Product Engineering
