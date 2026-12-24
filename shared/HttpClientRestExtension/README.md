[فارسی](./README.fa.md)

# HttpClientRestExtension


Extension library that provides a consistent abstraction for performing RESTful HTTP calls across microservices.

## Registration

```csharp
services.AddHttpClientRestExtension(configuration);
```

Configuration section (`appsettings.json`):

```json
{
  "HttpClientRest": {
    "DefaultProvider": "Default",
    "DefaultBaseUrl": "https://api.example.com/",
    "TimeoutSeconds": 10,
    "RetryCount": 2,
    "RetryBaseDelayMilliseconds": 250,
    "DefaultHeaders": {
      "User-Agent": "OnlineShop"
    }
  }
}
```

Environment variables should provide secrets or dynamic values (e.g., `HTTP_CLIENT_REST_BASE_URL`). The extension merges defaults with runtime options and exposes:

- `IHttpRestClient` – default client resolved via DI (`Scoped`).
- `IHttpRestClientFactory` – resolve providers by name when multiple external systems exist.

## Usage

```csharp
public class SampleService
{
    private readonly IHttpRestClient _restClient;

    public SampleService(IHttpRestClient restClient)
    {
        _restClient = restClient;
    }

    public async Task<string> FetchAsync(CancellationToken cancellationToken)
    {
        return await _restClient.GetAsync("/v1/api/Customers", ct: cancellationToken);
    }
}
```

The default provider uses `IHttpClientFactory` under the hood, adds configured headers, and throws rich exceptions when remote endpoints respond with non-success statuses. `TimeoutSeconds` controls the underlying `HttpClient.Timeout` and the built-in retry policy automatically retries transient failures (5xx/408/429 or network issues) up to `RetryCount` times with a linear backoff derived from `RetryBaseDelayMilliseconds`.

## Named Providers

For multi-upstream services, register named providers and resolve them through `IHttpRestClientFactory`:

```csharp
services.AddSingleton<IHttpRestClientProvider>(sp =>
    new NamedHttpRestClientProvider(
        "CatalogService",
        "CatalogServiceRestClient",
        sp.GetRequiredService<IHttpClientFactory>(),
        defaultHeaders: null,
        sp.GetRequiredService<ILoggerFactory>()));
```

This named provider support is part of the shared extension contract and should not be reimplemented in individual services.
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
- 2026-04-13: Added shared named-provider contract (`NamedHttpRestClientProvider`) for service-specific upstream clients and removed need for per-service custom wrappers.
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership
- Owner: Platform Engineering
