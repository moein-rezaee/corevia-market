[فارسی](./README.fa.md)

# Integrations Index

Last Updated: 2026-04-12
Owner: Platform Engineering
Status: Active
Version: 1.0.0

## Purpose
This directory is the global entry point for customer-facing and partner integration guides.

## Scope
- Cross-service integration references
- External consumer onboarding links
- Service-level integration guide mapping

## Prerequisites
- Access to the target service integration documentation
- Understanding of service contracts and authentication requirements

## Configuration
- Global docs index links to this folder from [../INDEX.md](../INDEX.md)
- Service-specific integration guides remain under each service `docs/integrations/`

## Run / Usage
1. Start from the service relevant to your integration.
2. Open that service integration README.
3. Follow contract and acceptance notes in corresponding specs.

## Validation / Verification
- Every listed integration link must resolve.
- EN/FA language pair must remain synchronized.

## Troubleshooting
- If an integration guide is missing, check the service folder under `<Service>/docs/integrations/`.
- If a link is stale, update both index and language pair in the same change.

## Change Log
- 2026-04-12: Added global integrations index to satisfy docs navigation contract.

## Ownership
- Platform Engineering
