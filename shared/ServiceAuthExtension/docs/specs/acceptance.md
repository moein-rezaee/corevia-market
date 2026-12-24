[فارسی](./acceptance.fa.md)

# ServiceAuthExtension Acceptance Spec

## Scenario 1: Registration

- Given valid configuration exists
- When extension registration method executes
- Then required services are resolved from DI

## Scenario 2: Runtime Behavior

- Given extension is configured
- When a consumer uses the extension contract
- Then behavior matches documented extension responsibilities
- And EventAuth subject allow-list validation succeeds when configured value matches either introspection `sub` or `client_id`.
- And `ServiceAuth:TokenEndpoint=/token` is resolved against `ServiceAuth:IdentityBaseUrl` instead of being treated as a local file URL.
- And `ServiceAuth:IntrospectionEndpoint=/introspect` is resolved against Identity discovery/base URL instead of being treated as a local file URL.

## Scenario 3: Failure Behavior

- Given invalid or missing critical configuration
- When extension initializes
- Then failure is explicit with actionable error details

## Last Updated

- 2026-07-03
