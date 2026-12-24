[فارسی](./contracts.fa.md)

# ServiceAuthExtension Contracts Spec

## Public Contract

- Dependency-injection extension method and exported abstractions are the public contract surface.

## Behavioral Contract

- Extension behavior must remain backward compatible unless explicitly versioned.
- Configuration and provider validation must fail fast with clear errors.
- Event auth subject validation must accept configured subject match against either token `sub` or `client_id` claim.
- `ServiceAuth:TokenEndpoint` accepts either:
  - an absolute `http`/`https` URL, or
  - a relative path (for example `/token`) that must be resolved against `ServiceAuth:IdentityBaseUrl`.
- `ServiceAuth:IntrospectionEndpoint` accepts either:
  - an absolute `http`/`https` URL, or
  - a relative path (for example `/introspect`) that must be resolved against the configured Identity discovery/base URL.
- Absolute non-HTTP schemes (for example `file://`) are invalid and must fail explicitly.

## Discovery Consumer Configuration Contract
- Identity endpoint resolution should support `ServiceDiscovery:Services:Identity` configuration with `ServiceName` and/or `ServiceNames` plus optional `Scheme`.
- Direct `ServiceAuth:IdentityBaseUrl` is an optional fallback path and should not be mandatory when discovery consumer config exists.
- Backward-compatible fallback to legacy `IDENTITY_BASE_URL` (already loaded into `IConfiguration`) must remain supported.
- In services that adopt discovery consumer config for Identity, direct Identity base-url secret keys should be removed from Vault unless an explicit fallback contract is defined.

## Discovery Consumer Configuration Contract
- Identity endpoint resolution should support `ServiceDiscovery:Services:Identity` configuration with `ServiceName` and/or `ServiceNames` plus optional `Scheme`.
- Direct `ServiceAuth:IdentityBaseUrl` is an optional fallback path and should not be mandatory when discovery consumer config exists.
- Backward-compatible fallback to legacy `IDENTITY_BASE_URL` (already loaded into `IConfiguration`) must remain supported.
- In services that adopt discovery consumer config for Identity, direct Identity base-url secret keys should be removed from Vault unless an explicit fallback contract is defined.

## Compatibility Contract

- Must remain compatible with consuming services using current public API.
- Breaking changes require version bump and changelog/spec updates.

## Last Updated

- 2026-07-03
