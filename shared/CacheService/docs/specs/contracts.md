[فارسی](./contracts.fa.md)

# CacheService Contracts Spec

## Public Contract
- Dependency-injection extension method and exported abstractions are the public contract surface.
- `ICacheService.TrySetAsync<T>(key, value, ttl, cancellationToken)` is the atomic create-if-absent contract.

## Behavioral Contract
- Extension behavior must remain backward compatible unless explicitly versioned.
- Configuration and provider validation must fail fast with clear errors.
- `TrySetAsync` must create the cache entry only when the key does not already exist.
- Concurrent snapshot fetch calls for the same primary cache key (`GetOrFetchAsync` or `RefreshAsync`) must share one in-flight fetch within the process.
- A caller cancelling its wait must not cancel the shared fetch for other callers; the provider/client timeout remains the upper bound.
- Redis provider semantics must match `SET key value NX EX/PX ttl`.
- Memory provider may implement process-local parity for local/test use, but it is not a distributed runtime guarantee.

## Compatibility Contract
- Must remain compatible with consuming services using current public API.
- Breaking changes require version bump and changelog/spec updates.

## Last Updated
- 2026-06-18
