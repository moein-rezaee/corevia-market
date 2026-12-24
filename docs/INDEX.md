[فارسی](./INDEX.fa.md) | [Wiki](./WIKI.md)

# Documentation Index

Last Updated: 2026-03-29
Owner: Platform Engineering
Status: Active
Version: 1.1.0

## Purpose
This file is the main human-friendly entry point to the repository documentation.

## Scope
- Standards and governance
- Service documentation and specs
- Customer-facing integration guides
- Operations, audits, and runbooks

## Prerequisites
- Basic familiarity with the repository structure
- Access to the service folders and shared `docs/` directory

## Configuration
- Documentation standard:
  - [DOCUMENTATION_STANDARD.md](./standards/DOCUMENTATION_STANDARD.md)
  - [DOCUMENTATION_STANDARD.fa.md](./standards/DOCUMENTATION_STANDARD.fa.md)
- Technical template:
  - [TECHNICAL_DOCUMENT_TEMPLATE.md](./templates/TECHNICAL_DOCUMENT_TEMPLATE.md)
  - [TECHNICAL_DOCUMENT_TEMPLATE.fa.md](./templates/TECHNICAL_DOCUMENT_TEMPLATE.fa.md)

## Run / Usage

### For All Developers - Start Here
1. **Setup:** [setup/GETTING_STARTED.md](./setup/GETTING_STARTED.md) - Local development setup
2. **System Understanding:** [architecture/README.md](./architecture/README.md) - System overview
3. **Standards:** [standards/DOCUMENTATION_STANDARD.md](./standards/DOCUMENTATION_STANDARD.md) - Mandatory rules
4. **Guidelines:** [guidelines/README.md](./guidelines/README.md) - Coding and workflow rules

### By Role
- **Backend Developer:** Service README → [api/README.md](./api/README.md) → [testing/README.md](./testing/README.md)
- **Frontend Developer:** [setup/GETTING_STARTED.md](./setup/GETTING_STARTED.md) → [architecture/README.md](./architecture/README.md) → Service README
- **DevOps/Operations:** [architecture/README.md](./architecture/README.md) → Infrastructure README → [testing/README.md](./testing/README.md)
- **AI Agent:** [ai/README.md](./ai/README.md) → then follow relevant service/architecture docs

### By Purpose
- **Learning the system:** [architecture/README.md](./architecture/README.md)
- **API reference:** [api/README.md](./api/README.md)
- **Integration:** `<Service>/docs/integrations/`
- **Testing:** [testing/README.md](./testing/README.md)
- **Workflows:** [guidelines/README.md](./guidelines/README.md)
- **AI guidance:** [ai/README.md](./ai/README.md)

Quick links:
- Full curated wiki: [WIKI.md](./WIKI.md)
- Docs audit: `scripts/docs/audit.sh`

## Validation / Verification
- English/Persian pairs must exist for documentation files
- Reciprocal language links must be present
- Run `scripts/docs/audit.sh` before considering a documentation task done

## Troubleshooting
- If you do not know where a document belongs:
  - Internal service behavior: service `README.md` or `docs/specs/`
  - External consumer onboarding: `docs/integrations/` or `<Service>/docs/integrations/`
  - Operational maintenance: `docs/` runbooks or service README
- If a document feels duplicated, prefer one canonical location and link to it from indexes

## Change Log
- 2026-03-29: Replaced fragmented index content with curated navigation and integration-guide routing.

## Ownership
- Platform Engineering

## Start Here
- Setup: [setup/GETTING_STARTED.md](./setup/GETTING_STARTED.md)
- Standards: [standards/DOCUMENTATION_STANDARD.md](./standards/DOCUMENTATION_STANDARD.md)
- Repo overview: [../README.md](../README.md)
- Curated wiki: [WIKI.md](./WIKI.md)

## Documentation Structure

### 📚 Foundation
- [standards/](./standards/) - Mandatory documentation & engineering standards
- [templates/](./templates/) - Reusable document templates
- [specs/](./specs/) - Global service specifications

### 🏗️ System Design
- [architecture/](./architecture/) - System architecture and service interactions
- [api/](./api/) - API specifications and contracts
- [guidelines/](./guidelines/) - Coding and workflow standards

### 🔧 Development
- [setup/](./setup/) - Local development setup and getting started
- [testing/](./testing/) - Testing strategies and frameworks
- [ai/](./ai/) - AI agent guidance and documentation for AI
- [../agents/](../agents/) - Central agent policy index and entrypoint

### 🚀 Operations
- [integrations/](./integrations/) - Customer-facing integration guides (when available)

## Services
- [Gateway](../Gateway/README.md)
- [IdentityService](../IdentityService/README.md)
- [OTPService](../OTPService/README.md)
- [NotificationService](../NotificationService/README.md)
- [CustomerService](../CustomerService/README.md)
- [CatalogService](../CatalogService/README.md)
- [BasketService](../BasketService/README.md)
- [OrderService](../OrderService/README.md)
- [InvoiceService](../InvoiceService/README.md)
- [PaymentService (corevia-payment)](https://gitlab.example.invalid/corevia/payment/-/blob/develop/README.md)
- [SepidarGateway](../SepidarGateway/README.md)

## Service Specs
- [Global Specs](./specs/README.md)
- [Identity Specs](../IdentityService/docs/specs/README.md)
- [Identity MCP Runtime Implementation Evidence](../IdentityService/docs/specs/mcp-runtime-implementation-evidence.md)
- [Payment Specs (corevia-payment)](https://gitlab.example.invalid/corevia/payment/-/blob/develop/docs/specs/README.md)
- [Order Specs](../OrderService/docs/specs/README.md)
- [Invoice Specs](../InvoiceService/docs/specs/README.md)

## Roadmaps
- [Unified Market Payment and Nikplus UI Roadmap](./roadmaps/market-payment-profile-roadmap.md)
- [IdentityService MCP Sibling Adapter Roadmap](./roadmaps/services/identity-service-mcp-roadmap.md)
- [Market Payment, Profile, and Signup Decisions](./decisions/market-payment-profile-decision-log.md)
- [IdentityService MCP Architecture Decisions](./decisions/identity-service-mcp-decision-log.md)

## Customer Integrations
- [IdentityService Integration Guides](../IdentityService/docs/integrations/README.md)
- [NopCommerce M2M Guide](../IdentityService/docs/integrations/NOPCOMMERCE_M2M_INTEGRATION.md)

## Operations And Audits
- [Current Status](./CURRENT_STATUS.md)
- [Priority Action Plan](./PRIORITY_ACTION_PLAN.md)
- [Architecture Audit](./ARCHITECTURE_AUDIT.md)
- [Code Audit Final Report](./CODE_AUDIT_FINAL_REPORT.md)
- [Backend Infrastructure Audit](./BACKEND_INFRASTRUCTURE_AUDIT.md)
- [Payment Status Audit](./PAYMENT_STATUS_AUDIT.md)
- [Seed Troubleshooting](./SEEDING_TROUBLESHOOTING.md)

## Shared Libraries And Scripts
- Shared:
  - [Swagger](../shared/Swagger/README.md)
  - [ErrorHandling](../shared/ErrorHandling/README.md)
  - [JwtSecurityExtension](../shared/JwtSecurityExtension/README.md)
  - [ServiceAuthExtension](../shared/ServiceAuthExtension/README.md)
- Scripts:
  - [scripts/README.md](../scripts/README.md)
  - [Device Register](../scripts/device-register/README.md)
  - [OTP Reader](../scripts/otp-reader/README.md)
  - [Refresh Token](../scripts/refresh-token/README.md)
