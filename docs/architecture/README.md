[فارسی](./README.fa.md)

# Architecture Documentation

Last Updated: 2026-04-12
Owner: Platform Engineering
Status: Active
Version: 1.0.0

## Purpose
This directory contains high-level architecture documentation for the OnlineShop microservices platform.

## Scope
- System architecture overview
- Service interaction diagrams
- Data flow and integration patterns
- Deployment architecture
- Networks and infrastructure topology

## Prerequisites
- Familiarity with microservices concepts
- Basic understanding of service boundaries
- Knowledge of the project structure (see [README.md](.../README.md))

## Contents

### Core Architecture
- [ARCHITECTURE_OVERVIEW.md](./OVERVIEW.md) - High-level system design and service topology
- [SERVICE_INTERACTIONS.md](./SERVICE_INTERACTIONS.md) - How services communicate and integrate
- [DATA_FLOW.md](./DATA_FLOW.md) - Data movement across services
- [DEPLOYMENT_ARCHITECTURE.md](./DEPLOYMENT_ARCHITECTURE.md) - Production deployment structure
- [NETWORKING.md](./NETWORKING.md) - Network topology and Docker Compose setup

### Patterns & Design
- [CQRS_PATTERN.md](./CQRS_PATTERN.md) - Command Query Responsibility Segregation usage
- [EVENT_DRIVEN_DESIGN.md](./EVENT_DRIVEN_DESIGN.md) - Event-driven architecture patterns
- [API_GATEWAY_PATTERN.md](./API_GATEWAY_PATTERN.md) - Gateway routing and aggregation

### Documentation
- See [../INDEX.md](../INDEX.md) for full documentation index
- See [.guidelines/](../guidelines/) for coding and documentation standards

## Configuration
- Architecture diagrams: Stored as `.drawio` files in this directory
- Sequence diagrams: Stored as `sequence_*.md` with Mermaid syntax
- Decision records: `ADR_*.md` files

## Run / Usage
1. **For system understanding:** Start with [ARCHITECTURE_OVERVIEW.md](./OVERVIEW.md)
2. **For service integration:** Read [SERVICE_INTERACTIONS.md](./SERVICE_INTERACTIONS.md)
3. **For deployment:** Read [DEPLOYMENT_ARCHITECTURE.md](./DEPLOYMENT_ARCHITECTURE.md)
4. **For specific pattern:** Search by pattern name in this directory

## Validation / Verification
- Architecture docs must align with actual code implementation
- Service interactions must match integration event subscriptions
- Deployment diagrams must match real docker-compose and infrastructure configs
- Run validation: `scripts/docs/audit.sh`

## Troubleshooting
- **Service communication failing?** Check [SERVICE_INTERACTIONS.md](./SERVICE_INTERACTIONS.md)
- **Data not flowing?** Check [DATA_FLOW.md](./DATA_FLOW.md)
- **Network issues?** Check [NETWORKING.md](./NETWORKING.md)
- **Deployment problems?** Check [DEPLOYMENT_ARCHITECTURE.md](./DEPLOYMENT_ARCHITECTURE.md)

## Change Log
- 2026-04-12: Architecture documentation directory created with placeholder structure

## Ownership
- Platform Engineering
- Service Architecture Leads
