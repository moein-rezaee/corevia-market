[فارسی](./contracts.fa.md)

# API Contracts


## Endpoint
- Method:
- Path:
- Auth:

## Request
- Headers:
- Body schema:

## Responses
- 200/201:
- 400:
- 401:
- 403:
- 404:
- 409:
- 422:
- 500:

## Error Contract
- Error code:
- Message format:
- Field-level validation format:

## Versioning
- Contract version:
- Breaking change:

<!-- CHANGE_GOVERNANCE_SPEC_2026_02_17 -->
## Change Governance Requirements

- Version bump evaluation is required for every change.
- If runtime/deployment behavior changes, update main environment version keys and project version metadata when applicable.
- Spec and implementation must be updated together when contracts/behavior/validation/error handling change.
- Implementation quality must preserve:
  - Clean Code
  - Clean Architecture boundaries
  - CQRS + Vertical Slice compatibility
