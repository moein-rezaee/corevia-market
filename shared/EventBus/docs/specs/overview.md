[فارسی](./overview.fa.md)

# EventBus Overview Spec

## Goal
Define scope and responsibilities for the EventBus shared extension.

## Scope
- Runtime behavior exposed by this extension.
- Dependency-injection and integration boundaries.
- Expected configuration and compatibility expectations.

## Non-Goals
- Service-specific business logic.
- Cross-service API contract ownership.

## Reliability
- Inbox, Outbox, and Reply state are optional and are stored in the configured Redis provider, never in a provider-owned customer database.
- Outbox records never contain an expiring authentication token; a token is acquired immediately before each broker attempt.
- Inbox completion is idempotent per consumer queue and event ID, with bounded TTL.
- Broker retries use exponential backoff with jitter and a per-route circuit breaker. An open circuit stops broker calls until the cool-down expires and then allows one half-open probe.
- Consumer failures are acknowledged into Redis Outbox with a delayed retry when reliability is enabled; immediate RabbitMQ requeue is never used for handler failures.

## Last Updated
- 2026-04-08
