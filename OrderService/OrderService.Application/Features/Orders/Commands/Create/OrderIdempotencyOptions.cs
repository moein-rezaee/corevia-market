namespace OrderService.Application.Features.Orders.Commands.Create;

/// <summary>
/// Customer-scoped, Consul-first gate for persisted order-creation
/// idempotency (docs/specs/sepidardb-provider-development-roadmap.md, Item
/// C). Default off: CreateOrderCommandHandler keeps its existing
/// process-lifetime-only in-memory dedup unless a customer explicitly opts
/// into the Redis-backed persisted version. Provider-independent on purpose
/// - the duplicate-order risk this closes exists for SepidarDB and for
/// SepidarRest's own direct/synchronous path alike (SepidarRest's async
/// queued path already has its own Redis-backed dedup and is unaffected
/// either way) - and some deployments (SepidarRest-only, or a modular
/// monolith) have no dedicated SQL Server database at all, so this
/// deliberately reuses the cache service every OrderService deployment
/// already has, instead of a new database dependency.
/// </summary>
public sealed class OrderIdempotencyOptions
{
	public const string SectionName = "OrderIdempotency";

	public bool Enabled { get; set; }

	/// <summary>How long a completed order's result stays cached for a repeat request with the same BasketId.</summary>
	public int ResultTtlHours { get; set; } = 24;

	/// <summary>
	/// How long a claim on a BasketId is held while that order is being
	/// created. Bounds how long a crashed attempt (claimed, never
	/// completed/abandoned) blocks a retry for the same BasketId.
	/// </summary>
	public int ClaimTtlSeconds { get; set; } = 60;

	/// <summary>How many times a request that lost the claim race polls for the winner's result before giving up.</summary>
	public int WaitForResultAttempts { get; set; } = 5;

	/// <summary>Delay between polls while waiting for a concurrent request's result.</summary>
	public int WaitForResultDelayMilliseconds { get; set; } = 300;
}
