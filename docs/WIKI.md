[فارسی](./WIKI.fa.md) | [Index](./INDEX.md)

# Documentation Wiki

Last Updated: 2026-03-29
Owner: Platform Engineering
Status: Active
Version: 1.1.0

## Purpose
This wiki is the curated navigation layer for the documentation set. It is intentionally selective and points to the most useful documents instead of listing every markdown file in the repository.

## Scope
- Team onboarding
- Service discovery
- Customer-facing integration discovery
- Operational and audit navigation

## Prerequisites
- Read the repository README first if you are new to the project
- Use service READMEs before diving into specs

## Configuration
- Documentation rules are defined in [DOCUMENTATION_STANDARD.md](./standards/DOCUMENTATION_STANDARD.md)
- Specs are stored globally in [docs/specs](./specs/README.md) and per service under `<Service>/docs/specs/`
- Customer-facing integration guides live in `docs/integrations/` or `<Service>/docs/integrations/`

## Run / Usage
Recommended reading paths:

### New engineer
- [README.md](../README.md)
- [INDEX.md](./INDEX.md)
- Service README of the area you are changing
- Service specs of the same area

### Backend implementation change
- Service README
- Service specs
- Shared library README if the change uses a shared extension
- Relevant audit or architecture doc if the change is cross-cutting

### Customer or partner integration
- [IdentityService Integration Guides](../IdentityService/docs/integrations/README.md)
- [NopCommerce M2M Guide](../IdentityService/docs/integrations/NOPCOMMERCE_M2M_INTEGRATION.md)

### Operational troubleshooting
- [CURRENT_STATUS.md](./CURRENT_STATUS.md)
- [SEEDING_TROUBLESHOOTING.md](./SEEDING_TROUBLESHOOTING.md)
- Service README
- Relevant audit document

## Validation / Verification
- Use `scripts/docs/audit.sh` to verify structure and language-link consistency
- Prefer canonical docs over duplicates; if you need the same information elsewhere, link to it

## Troubleshooting
- If you cannot find a document:
  - Search the service README first
  - Then search the service `docs/specs/`
  - Then check integration guides or root `docs/`
- If a customer-facing guide is sitting in a service root, move it to `<Service>/docs/integrations/`

## Change Log
- 2026-03-29: Replaced raw file dump with curated navigation paths.

## Ownership
- Platform Engineering

## Curated Links

### Standards
- [Documentation Standard](./standards/DOCUMENTATION_STANDARD.md)
- [Documentation Template](./templates/TECHNICAL_DOCUMENT_TEMPLATE.md)

### Core Services
- [IdentityService](../IdentityService/README.md)
- [CatalogService](../CatalogService/README.md)
- [BasketService](../BasketService/README.md)
- [OrderService](../OrderService/README.md)
- [InvoiceService](../InvoiceService/README.md)
- [PaymentService (corevia-payment)](https://gitlab.example.invalid/corevia/payment/-/blob/develop/README.md)
- [Gateway](../Gateway/README.md)
- [SepidarGateway](../SepidarGateway/README.md)

### Specs
- [Global Specs](./specs/README.md)
- [Payment Specs (corevia-payment)](https://gitlab.example.invalid/corevia/payment/-/blob/develop/docs/specs/README.md)
- [Order Specs](../OrderService/docs/specs/README.md)
- [Invoice Specs](../InvoiceService/docs/specs/README.md)
- [Identity Specs](../IdentityService/docs/specs/README.md)

### Customer Integrations
- [IdentityService Integration Guides](../IdentityService/docs/integrations/README.md)
- [NopCommerce M2M Guide](../IdentityService/docs/integrations/NOPCOMMERCE_M2M_INTEGRATION.md)

### Operations
- [Current Status](./CURRENT_STATUS.md)
- [Priority Action Plan](./PRIORITY_ACTION_PLAN.md)
- [Architecture Audit](./ARCHITECTURE_AUDIT.md)
- [Code Audit Final Report](./CODE_AUDIT_FINAL_REPORT.md)
- [Payment Status Audit](./PAYMENT_STATUS_AUDIT.md)
- [Seeding Troubleshooting](./SEEDING_TROUBLESHOOTING.md)

### Shared Libraries And Scripts
- [shared/Swagger](../shared/Swagger/README.md)
- [shared/ErrorHandling](../shared/ErrorHandling/README.md)
- [shared/ServiceAuthExtension](../shared/ServiceAuthExtension/README.md)
- [scripts/README.md](../scripts/README.md)
- [Device Register](../scripts/device-register/README.md)
- [OTP Reader](../scripts/otp-reader/README.md)
