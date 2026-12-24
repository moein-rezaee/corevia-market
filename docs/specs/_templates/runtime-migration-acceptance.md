[فارسی](./runtime-migration-acceptance.fa.md)

# Runtime Migration Acceptance Template


## Scenario 1: Local Audit And Cleanup
- Given:
- When:
- Then:

## Scenario 2: Centralized Config And Secrets
- Given:
- When:
- Then:

## Scenario 3: Discovery And Bootstrap
- Given:
- When:
- Then:

## Negative Scenarios
- Missing required config:
- Missing required secret:
- Provider `401/403`:
- Invalid path/mount/prefix:
- Discovery registration failure:
- Bootstrap order violation:

## Observability
- Required logs from shared `Logging`:
- Required error shape/exception path from shared `ErrorHandling`:
- Required operator-facing human-readable messages:

## Final Review Gate
- Local files cleaned after migration:
- Real runtime tokens/credentials validated:
- `IConfiguration` injection validated:
- At least one config/secret-dependent endpoint passes smoke test:
- Discovery registration and health endpoint validated:

<!-- CHANGE_GOVERNANCE_SPEC_2026_02_17 -->
## Change Governance Requirements

- Version bump evaluation is required for every change.
- If runtime/deployment behavior changes, update main environment version keys and project version metadata when applicable.
- Spec and implementation must be updated together when contracts/behavior/validation/error handling change.
- Implementation quality must preserve:
  - Clean Code
  - Clean Architecture boundaries
  - CQRS + Vertical Slice compatibility
