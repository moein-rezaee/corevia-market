[فارسی](./acceptance.fa.md)

# CacheService Acceptance Spec

## Scenario 1: Registration
- Given valid configuration exists
- When extension registration method executes
- Then required services are resolved from DI

## Scenario 2: Runtime Behavior
- Given extension is configured
- When a consumer uses the extension contract
- Then behavior matches documented extension responsibilities

## Scenario 3: Atomic Create-if-absent
- Given two consumers call `TrySetAsync` for the same key and TTL
- When the Redis provider handles those calls
- Then only one call returns `true`
- And the existing value is not overwritten by the losing call
- And the key has the requested TTL

## Scenario 4: Failure Behavior
- Given invalid or missing critical configuration
- When extension initializes
- Then failure is explicit with actionable error details

## Scenario 5: Concurrent Snapshot Fetch
- Given a snapshot is missing for a primary cache key
- When multiple consumers call `GetOrFetchAsync` or `RefreshAsync` for that key at the same time
- Then the provider fetch is started once within the process
- And all callers that remain connected observe the same result
- And cancellation of one caller does not cancel the shared fetch for the others

## Last Updated
- 2026-09-06
