[فارسی](./DOCUMENTATION_STANDARD.fa.md)

# Documentation Standard (Mandatory)


## 1. Purpose
This standard defines mandatory rules for writing, maintaining, using, and operating all project documentation.
It applies to monorepo-level docs, service docs, frontend docs, scripts docs, and infrastructure docs.

## 2. Scope
- Repository root docs (`README*`, `docs/*`)
- Service docs (`<Service>/README*`, `<Service>/docs/*`)
- Frontend docs (`../corevia-nikplus-ui/docs/*`)
- Script docs (`scripts/**/README*`, `scripts/docs/*`)
- Infrastructure docs (`infrastructure/**/README*`, related specs)
- Customer-facing integration guides for external consumers and partners

## 3. Language Rule (Bilingual)
- Every significant documentation file must have:
  - English: `name.md`
  - Persian: `name.fa.md`
- Both files must include reciprocal links at the top.
- Both versions must be semantically aligned (not placeholder-only).
- Exception: `AGENTS.md` files are execution-policy files for agents and do not require a `.fa.md` pair.

## 4. Required Sections (for operational/technical docs)
Every non-trivial doc must include these sections in this order (or equivalent naming):
1. `Purpose`
2. `Scope`
3. `Prerequisites`
4. `Configuration`
5. `Run / Usage`
6. `Validation / Verification`
7. `Troubleshooting`
8. `Change Log`
9. `Ownership`

Notes:
- Specs under `docs/specs` may keep their own format (`overview/contracts/acceptance/changelog`) but still need language pairing.
- Very small reference docs can omit sections only if explicitly marked as `Reference` and linked from a parent doc.
- Customer-facing integration guides may use service-specific structure when placed under `docs/integrations/` or `<Service>/docs/integrations/`, but they must still have language pairing, reciprocal links, and clear audience/scope.

## 5. Metadata Rule
Each major doc should contain a compact metadata block near the top:
- `Last Updated` (ISO date)
- `Owner` (team or service)
- `Status` (`Draft`, `Active`, `Deprecated`)
- `Version` (doc revision)

## 6. Linking Rule (Wiki Style)
- Every major doc must link to:
  - Parent index (`docs/INDEX.md` and `docs/INDEX.fa.md`)
  - Related service/spec docs
  - Its language pair
- Dead links and orphan docs are not allowed.

## 7. Maintenance Rule
- Any code/config behavior change must update relevant docs in the same change.
- Any API/contract change must update specs in the same change.
- Any deployment/runtime change must update runbook/troubleshooting sections.
- Version bump policy must be reflected in docs when release behavior changes.
- For every production-impacting change, the following must be done atomically in one change:
  - bump service/project version (`.csproj` or project version source),
  - bump main/real environment version key (not example-only env files),
  - update both English and Persian documentation for the changed behavior.
- `.env.example` updates alone are not sufficient for release changes; real/main environment files must be updated.

## 8. Quality Gate (Required)
A documentation change is accepted only if:
- Bilingual pair exists
- Required sections exist (or valid exception)
- Reciprocal language links exist
- No placeholder-only content for major docs
- Audit script passes

## 9. Folder Convention
- Global standards: `docs/standards/`
- Reusable templates: `docs/templates/`
- Global specs: `docs/specs/`
- Global external integration guides: `docs/integrations/`
- Service specs: `<Service>/docs/specs/`
- Service-specific external integration guides: `<Service>/docs/integrations/`
- Frontend specs: `../corevia-nikplus-ui/docs/specs/`
- Script specs: `scripts/docs/specs/`

## 10. Enforcement
- Use `scripts/docs/audit.sh` to validate structure and minimum quality.
- AGENTS rules reference this file as mandatory baseline.

## 11. Definition of Done (Documentation)
A task is not done unless implementation and documentation are both updated and validated.
It is also not done unless required project/main-env version bumps are completed and documented.

## Last Updated
- 2026-02-17

## Owner
- Platform Engineering

## Status
- Active

## Version
- 1.0.0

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
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership
- Owner: Platform Engineering
