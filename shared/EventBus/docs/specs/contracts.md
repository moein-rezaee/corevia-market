[فارسی](./contracts.fa.md)

# EventBus Contracts Spec

## Public Contract
- Dependency-injection extension method and exported abstractions are the public contract surface.

## Behavioral Contract
- Extension behavior must remain backward compatible unless explicitly versioned.
- Configuration and provider validation must fail fast with clear errors.
- Pub/Sub fan-out contract: each consumer service must use a dedicated queue bound to the shared exchange; sharing one queue between different services is unsupported and results in competing-consumer behavior.
- `EventBus:InboxEnabled`, `EventBus:OutboxEnabled`, and `EventBus:ReplyEnabled` control the reliability features independently.
- When Outbox is enabled without a reliability store, publishing fails explicitly so the source CDC position is not advanced.
- Redis keys are namespaced under `corevia:eventbus:` and expire according to configured TTL values.
- `EventBus:CircuitBreakerEnabled`, `EventBus:CircuitBreakerFailureThreshold`, and `EventBus:CircuitBreakerOpenSeconds` control the broker circuit breaker.
- `EventBus:RetryExponentialBackoff`, `EventBus:RetryMaxDelayMs`, and `EventBus:RetryJitterMs` prevent synchronized retry bursts.
- Consumer handler failures must not be immediately requeued; with Redis Outbox enabled they are delayed and retried from Redis.

## Compatibility Contract
- Must remain compatible with consuming services using current public API.
- Breaking changes require version bump and changelog/spec updates.

## Last Updated
- 2026-04-14
