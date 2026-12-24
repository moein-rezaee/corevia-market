[فارسی](./acceptance.fa.md)

# EventBus Acceptance Spec

## Scenario 1: Registration
- Given valid configuration exists
- When extension registration method executes
- Then required services are resolved from DI

## Scenario 2: Runtime Behavior
- Given extension is configured
- When a consumer uses the extension contract
- Then behavior matches documented extension responsibilities
- And two different services with two different `ConsumerQueue` values consume the same published event independently.

## Scenario 3: Failure Behavior
- Given invalid or missing critical configuration
- When extension initializes
- Then failure is explicit with actionable error details

## Scenario 4: Durable delivery
- Given Redis, Inbox, and Outbox are enabled
- When RabbitMQ is unavailable or an event is redelivered
- Then the event remains in Redis until TTL, authentication is refreshed per attempt, and a completed event is dispatched at most once per consumer queue.

## Scenario 5: Circuit breaker and bounded retry
- Given broker publishing fails repeatedly
- When the configured failure threshold is reached
- Then the route circuit opens, no broker request is sent during the open interval, and only one half-open probe is allowed after the interval.
- And retry delays use exponential backoff with jitter and never immediate-requeue a failed handler delivery.

## Last Updated
- 2026-04-14
