[فارسی](./README.fa.md)


CacheExtension (Redis/Memory) with Encryption

- Abstractions:
  - `ICacheService`: `SetAsync`, `TrySetAsync`, `GetAsync`, `SetEncryptedAsync`, `GetDecryptedAsync`, `RemoveAsync`, `ExistsAsync`.
  - `ICacheServiceFactory`: `GetDefault()`, `Get(kind)`, `GetAll()`.
  - `ICacheCrypto`: AES helper (wired internally via DI).

- Configuration:
  - appsettings.json → `Cache:DefaultProvider` = `Redis` | `Memory` (default: Redis)
  - .env → `REDIS_HOST`, `REDIS_PORT`, `REDIS_USERNAME?`, `REDIS_PASSWORD?`, `CACHE_ENCRYPTION_KEY?`
  - If you use encrypted APIs, `CACHE_ENCRYPTION_KEY` must be set.

- Usage:
  - Register in Program.cs: `services.AddCacheExtension(Configuration);`
  - Atomic create-if-absent writes: `var created = await cache.TrySetAsync(key, value, ttl);`
  - Encrypted writes: `await cache.SetEncryptedAsync(key, value, ttl);`
  - Encrypted reads: `var value = await cache.GetDecryptedAsync<T>(key);`
  - Snapshot fallback:
    ```csharp
    var items = await snapshotCache.GetOrFetchAsync(new SnapshotCacheRequest<Item[]>
    {
        PrimaryKey = CacheKeys.Items,
        SnapshotKey = CacheKeys.ItemsSnapshot,
        PrimaryTtl = TimeSpan.FromMinutes(1),
        SnapshotTtl = TimeSpan.FromMinutes(60),
        ResourceName = "catalog items",
        Fetch = FetchItemsFromSepidarAsync
    }, cancellationToken);
    ```

- Providers:
  - Memory: in-process IMemoryCache, supports encrypted operations via `ICacheCrypto`.
  - Redis: StackExchange.Redis with JSON serialization for plain ops; base64(AES) for encrypted ops; `TrySetAsync` uses `SET NX` with TTL.

- Security:
  - Do not log secrets. Keep `CACHE_ENCRYPTION_KEY` in `.env` only.
  - AES-256/CBC with random IV per entry; key derived via SHA-256 from `CACHE_ENCRYPTION_KEY`.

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
