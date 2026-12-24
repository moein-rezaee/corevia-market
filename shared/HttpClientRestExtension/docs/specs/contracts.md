[فارسی](./contracts.fa.md)

# HttpClientRestExtension Contracts Spec

## Public Contract
- Dependency-injection extension method and exported abstractions are the public contract surface.
- Shared named provider implementation (`NamedHttpRestClientProvider`) is part of the extension contract for multi-upstream consumers.

## Behavioral Contract
- Extension behavior must remain backward compatible unless explicitly versioned.
- Configuration and provider validation must fail fast with clear errors.

## Compatibility Contract
- Must remain compatible with consuming services using current public API.
- Breaking changes require version bump and changelog/spec updates.

## Last Updated
- 2026-04-13
