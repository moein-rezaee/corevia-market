using CacheExtension.Abstractions;
using CacheExtension.Core;
using CacheExtension.Memory;
using EventBus.Abstractions;
using ErrorHandling.Core.Exceptions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OrderService.Application.Features.Orders.Commands.Create;
using OrderService.Domain.Entities;
using OrderService.Domain.Ports;
using Xunit;

namespace OrderService.Infrastructure.Tests;

/// <summary>
/// Exercises Item C's Redis-backed idempotency path (docs/specs/sepidardb-provider-development-roadmap.md)
/// against a real ICacheService implementation (in-memory, same atomic
/// SET-if-not-exists contract as Redis's TrySetAsync) rather than a mock, so
/// the claim/complete/race behavior is actually verified, not just compiled.
/// </summary>
public sealed class CreateOrderCommandHandlerIdempotencyTests
{
	private static ICacheService NewCache() =>
		new MemoryCacheService(
			new MemoryCache(new MemoryCacheOptions()),
			new CacheCrypto(Options.Create(new CacheEncryptionOptions())));

	private sealed class CountingOrderRepository : IOrderRepository
	{
		public int CreateCallCount;
		public IReadOnlyCollection<OrderItem> LastItems = [];
		private int _nextId = 1;

		public Task<Order> CreateAsync(
			Guid? businessReferenceId, string? customerId, string? currencyId, string? saleTypeId,
			string? stockId, string? addressId, DeliveryMethod? deliveryMethod, PaymentMethod? paymentMethod,
			double totalAmount, IReadOnlyCollection<OrderItem> items, CancellationToken cancellationToken,
			string? description = null)
		{
			Interlocked.Increment(ref CreateCallCount);
			LastItems = items.ToArray();
			var id = Interlocked.Increment(ref _nextId).ToString();
			return Task.FromResult(new Order
			{
				Id = id,
				CustomerId = customerId,
				Items = items.ToArray()
			});
		}

		public Task<Order?> GetAsync(string id, CancellationToken cancellationToken) => Task.FromResult<Order?>(null);
		public Task<Order?> GetByIdAsync(string id, CancellationToken cancellationToken) => Task.FromResult<Order?>(null);
		public Task UpdateAsync(Order order, CancellationToken cancellationToken) => Task.CompletedTask;
		public Task CloseAsync(Order order, CancellationToken cancellationToken) => Task.CompletedTask;
		public Task UnCloseAsync(Order order, CancellationToken cancellationToken) => Task.CompletedTask;
		public Task CloseBatchAsync(IReadOnlyCollection<Order> orders, CancellationToken cancellationToken) => Task.CompletedTask;
		public Task UnCloseBatchAsync(IReadOnlyCollection<Order> orders, CancellationToken cancellationToken) => Task.CompletedTask;
	}

	private sealed class NoopEventBus : IEventBus
	{
		public Task<bool> PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
			where TEvent : IIntegrationEvent
			=> Task.FromResult(true);

		public Task<int> PublishManyAsync<TEvent>(IEnumerable<TEvent> events, CancellationToken cancellationToken = default)
			where TEvent : IIntegrationEvent
			=> Task.FromResult(events.Count());
	}

	private sealed class TestCatalogResolver(Func<string, ProductResolutionResult?>? resolve = null) : ICatalogResolver
	{
		public Task<CatalogDefaults> GetDefaultsAsync(CancellationToken cancellationToken = default) =>
			Task.FromResult(new CatalogDefaults());

		public Task<IReadOnlyCollection<ItemValidationResult>> ValidateItemsAsync(
			IReadOnlyCollection<string> itemIds, CancellationToken cancellationToken = default) =>
			Task.FromResult<IReadOnlyCollection<ItemValidationResult>>([]);

		public Task<ProductResolutionResult?> ResolveProductByCodeAsync(
			string code, CancellationToken cancellationToken = default) =>
			Task.FromResult<ProductResolutionResult?>(resolve is null
				? new ProductResolutionResult { Code = code, Exists = false }
				: resolve(code));
	}

	private static CreateOrderCommandHandler NewHandler(
		ICacheService cache,
		IOrderRepository repo,
		bool enabled,
		ICatalogResolver? catalogResolver = null) =>
		new(
			repo,
			customerResolver: null!,
			catalogResolver: catalogResolver ?? new TestCatalogResolver(),
			logger: NullLogger<CreateOrderCommandHandler>.Instance,
			eventBus: new NoopEventBus(),
			cache: cache,
			idempotencyOptions: Options.Create(new OrderIdempotencyOptions { Enabled = enabled, WaitForResultAttempts = 3, WaitForResultDelayMilliseconds = 10 }));

	private static CreateOrderCommand NewCommand(
		Guid basketId,
		string? customerId = "cust-1",
		string itemId = "item-1",
		string? productCode = null) =>
		new(
			UserId: "user-1",
			PhoneNumber: null,
			BasketId: basketId,
			CustomerId: customerId,
			CustomerPhone: null,
			CustomerEmail: null,
			CustomerFirstName: null,
			CustomerLastName: null,
			CustomerNationalId: null,
			CustomerCode: null,
			CustomerLookupFields: null,
			Description: null,
			BillingAddress: null,
			BillingCity: null,
			BillingState: null,
			BillingPostcode: null,
			StockId: null,
			CurrencyId: null,
			SaleTypeId: null,
			AddressId: null,
			DeliveryMethod: null,
			PaymentMethod: null,
			TotalAmount: 10m,
			Items: [new CreateOrderItemCommand(itemId, null, null, null, null, 1, null, 0, 10, 0, null, null, null, 10, productCode)]);

	[Fact]
	public async Task ExplicitProductCode_ResolvesToSepidarBusinessIdBeforePersistence()
	{
		var repo = new CountingOrderRepository();
		var catalog = new TestCatalogResolver(code => new ProductResolutionResult
		{
			Code = code,
			Exists = true,
			Active = true,
			ProductId = "sepidar-item-42"
		});
		var handler = NewHandler(NewCache(), repo, enabled: false, catalogResolver: catalog);

		await handler.Handle(NewCommand(Guid.NewGuid(), itemId: "raw-woo-id", productCode: "SKU-42"), CancellationToken.None);

		Assert.Equal("sepidar-item-42", repo.LastItems.Single().ItemId);
	}

	[Fact]
	public async Task ExplicitUnknownProductCode_FailsBeforeOrderPersistence()
	{
		var repo = new CountingOrderRepository();
		var handler = NewHandler(NewCache(), repo, enabled: false);

		var exception = await Assert.ThrowsAsync<BadRequestException>(() =>
			handler.Handle(NewCommand(Guid.NewGuid(), customerId: null, productCode: "UNKNOWN-SKU"), CancellationToken.None));

		Assert.Equal("ProductCodeNotFound", exception.ErrorCode);
		Assert.Equal(0, repo.CreateCallCount);
	}

	[Fact]
	public async Task BlankProductCode_FailsBeforeOrderPersistence()
	{
		var repo = new CountingOrderRepository();
		var handler = NewHandler(NewCache(), repo, enabled: false);

		var exception = await Assert.ThrowsAsync<BadRequestException>(() =>
			handler.Handle(NewCommand(Guid.NewGuid(), productCode: "  "), CancellationToken.None));

		Assert.Equal("InvalidProductCode", exception.ErrorCode);
		Assert.Equal(0, repo.CreateCallCount);
	}

	[Fact]
	public async Task InactiveProductCode_FailsBeforeOrderPersistence()
	{
		var repo = new CountingOrderRepository();
		var catalog = new TestCatalogResolver(code => new ProductResolutionResult
		{
			Code = code,
			Exists = true,
			Active = false,
			ProductId = "sepidar-item-42"
		});
		var handler = NewHandler(NewCache(), repo, enabled: false, catalogResolver: catalog);

		var exception = await Assert.ThrowsAsync<BadRequestException>(() =>
			handler.Handle(NewCommand(Guid.NewGuid(), productCode: "SKU-42"), CancellationToken.None));

		Assert.Equal("ProductCodeInactive", exception.ErrorCode);
		Assert.Equal(0, repo.CreateCallCount);
	}

	[Fact]
	public async Task ExplicitProductCode_CatalogUnavailableFailsWithoutOrderPersistence()
	{
		var repo = new CountingOrderRepository();
		var catalog = new TestCatalogResolver(_ => null);
		var handler = NewHandler(NewCache(), repo, enabled: false, catalogResolver: catalog);

		var exception = await Assert.ThrowsAsync<ExternalServiceException>(() =>
			handler.Handle(NewCommand(Guid.NewGuid(), productCode: "SKU-42"), CancellationToken.None));

		Assert.Equal("CatalogProductVerificationUnavailable", exception.ErrorCode);
		Assert.Equal(0, repo.CreateCallCount);
	}

	[Fact]
	public async Task ExplicitProductCode_IncompleteCatalogMappingFailsWithoutOrderPersistence()
	{
		var repo = new CountingOrderRepository();
		var catalog = new TestCatalogResolver(code => new ProductResolutionResult
		{
			Code = code,
			Exists = true,
			Active = true,
			ProductId = " "
		});
		var handler = NewHandler(NewCache(), repo, enabled: false, catalogResolver: catalog);

		var exception = await Assert.ThrowsAsync<ExternalServiceException>(() =>
			handler.Handle(NewCommand(Guid.NewGuid(), productCode: "SKU-42"), CancellationToken.None));

		Assert.Equal("CatalogProductResolutionInvalid", exception.ErrorCode);
		Assert.Equal(0, repo.CreateCallCount);
	}

	[Fact]
	public async Task MissingProductCode_PreservesLegacyItemIdBehavior()
	{
		var repo = new CountingOrderRepository();
		var handler = NewHandler(NewCache(), repo, enabled: false);

		await handler.Handle(NewCommand(Guid.NewGuid(), itemId: "legacy-item-id"), CancellationToken.None);

		Assert.Equal("legacy-item-id", repo.LastItems.Single().ItemId);
	}

	[Fact]
	public async Task Disabled_PreservesExistingInMemoryBehavior_CreatesExactlyOnce()
	{
		var repo = new CountingOrderRepository();
		var handler = NewHandler(NewCache(), repo, enabled: false);
		var basketId = Guid.NewGuid();

		var first = await handler.Handle(NewCommand(basketId), CancellationToken.None);
		var second = await handler.Handle(NewCommand(basketId), CancellationToken.None);

		Assert.Equal(first.Id, second.Id);
		Assert.Equal(1, repo.CreateCallCount);
	}

	[Fact]
	public async Task Enabled_RepeatRequestAfterCompletion_ReturnsCachedResult_DoesNotCreateAgain()
	{
		var repo = new CountingOrderRepository();
		var cache = NewCache();
		var handler = NewHandler(cache, repo, enabled: true);
		var basketId = Guid.NewGuid();

		var first = await handler.Handle(NewCommand(basketId), CancellationToken.None);
		var second = await handler.Handle(NewCommand(basketId), CancellationToken.None);

		Assert.Equal(first.Id, second.Id);
		Assert.Equal(1, repo.CreateCallCount);
	}

	[Fact]
	public async Task Enabled_ConcurrentRequestsForSameBasket_CreateExactlyOnce()
	{
		var repo = new CountingOrderRepository();
		var cache = NewCache();
		var basketId = Guid.NewGuid();

		// Two independent handler instances (as two concurrent requests in
		// two different scopes/instances would be) racing for the same
		// claim key on a shared cache - this is the actual scenario Item C
		// must protect against, not just same-process reentrancy.
		var handlerA = NewHandler(cache, repo, enabled: true);
		var handlerB = NewHandler(cache, repo, enabled: true);

		var taskA = handlerA.Handle(NewCommand(basketId), CancellationToken.None);
		var taskB = handlerB.Handle(NewCommand(basketId), CancellationToken.None);

		var results = new List<string>();
		foreach (var task in new[] { taskA, taskB })
		{
			try
			{
				results.Add((await task).Id);
			}
			catch (ConflictException)
			{
				// The loser is allowed to observe a conflict if it arrives
				// before the winner's result is cached - acceptable per
				// this item's design (see HandlePersistedIdempotencyAsync).
			}
		}

		Assert.Equal(1, repo.CreateCallCount);
		Assert.True(results.Count >= 1);
		Assert.All(results, id => Assert.Equal(results[0], id));
	}

	[Fact]
	public async Task Enabled_FailedAttempt_ReleasesClaim_SoRetrySucceeds()
	{
		var cache = NewCache();
		var basketId = Guid.NewGuid();

		var failingRepo = new ThrowingOnceOrderRepository();
		var failingHandler = NewHandler(cache, failingRepo, enabled: true);

		await Assert.ThrowsAsync<InvalidOperationException>(
			() => failingHandler.Handle(NewCommand(basketId), CancellationToken.None));

		var repo = new CountingOrderRepository();
		var handler = NewHandler(cache, repo, enabled: true);
		var result = await handler.Handle(NewCommand(basketId), CancellationToken.None);

		Assert.NotNull(result);
		Assert.Equal(1, repo.CreateCallCount);
	}

	private sealed class ThrowingOnceOrderRepository : IOrderRepository
	{
		public Task<Order> CreateAsync(
			Guid? businessReferenceId, string? customerId, string? currencyId, string? saleTypeId,
			string? stockId, string? addressId, DeliveryMethod? deliveryMethod, PaymentMethod? paymentMethod,
			double totalAmount, IReadOnlyCollection<OrderItem> items, CancellationToken cancellationToken,
			string? description = null) =>
			throw new InvalidOperationException("Simulated Sepidar write failure.");

		public Task<Order?> GetAsync(string id, CancellationToken cancellationToken) => Task.FromResult<Order?>(null);
		public Task<Order?> GetByIdAsync(string id, CancellationToken cancellationToken) => Task.FromResult<Order?>(null);
		public Task UpdateAsync(Order order, CancellationToken cancellationToken) => Task.CompletedTask;
		public Task CloseAsync(Order order, CancellationToken cancellationToken) => Task.CompletedTask;
		public Task UnCloseAsync(Order order, CancellationToken cancellationToken) => Task.CompletedTask;
		public Task CloseBatchAsync(IReadOnlyCollection<Order> orders, CancellationToken cancellationToken) => Task.CompletedTask;
		public Task UnCloseBatchAsync(IReadOnlyCollection<Order> orders, CancellationToken cancellationToken) => Task.CompletedTask;
	}
}
