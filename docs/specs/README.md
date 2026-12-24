[فارسی](./README.fa.md)

# Monorepo Specs Guide


This folder is the global source of truth for cross-service behavior contracts.

## Purpose
Define repository-wide behavior contracts and release acceptance criteria.

## Scope
- Monorepo-level specifications
- Cross-service contracts and decisions
- Release acceptance and evolution history

## Structure
- `overview.md` : scope, architecture, ownership
- `contracts.md` : global API and versioning contracts
- `acceptance.md` : release-level acceptance criteria
- `changelog.md` : global spec evolution
- `_templates/` : templates for new features/services

## Rule
- Implementation, tests, and specs must be updated in the same change.
- Service-specific logic belongs in `<Service>/docs/specs/`.
- Frontend-specific behavior belongs in `../corevia-nikplus-ui/docs/specs/`.

## Governance
- Documentation standard is mandatory:
  - `docs/standards/DOCUMENTATION_STANDARD.md`
  - `docs/standards/DOCUMENTATION_STANDARD.fa.md`

## Last Updated
- 2026-02-17

## Prerequisites

- Prerequisite one

## Configuration

Configuration steps.

## Run / Usage

1. First step

## Validation / Verification

How to verify.

## Troubleshooting

Common issues.

## Change Log

- 2026-04-12: Initial creation

## Ownership

**Owners:** Team
