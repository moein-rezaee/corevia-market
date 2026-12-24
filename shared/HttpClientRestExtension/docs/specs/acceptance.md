[فارسی](./acceptance.fa.md)

# HttpClientRestExtension Acceptance Spec

## Scenario 1: Registration
- Given valid configuration exists
- When extension registration method executes
- Then required services are resolved from DI

## Scenario 2: Runtime Behavior
- Given extension is configured
- When a consumer uses the extension contract
- Then behavior matches documented extension responsibilities

## Scenario 4: Named Provider Resolution
- Given named providers are registered for multiple upstream systems
- When consumer resolves clients through `IHttpRestClientFactory.Get("<ProviderName>")`
- Then provider-specific clients are created without service-local wrapper implementations

## Scenario 3: Failure Behavior
- Given invalid or missing critical configuration
- When extension initializes
- Then failure is explicit with actionable error details

## Last Updated
- 2026-04-13
