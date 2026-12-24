using BusinessIdExtension.Core;
using ErrorHandling.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Data;
using Microsoft.Extensions.Options;
using OrderService.Domain.Entities;
using OrderService.Domain.Options;
using OrderService.Domain.Ports;
using OrderService.Infrastructure.SepidarDB.Data;
using OrderService.Infrastructure.SepidarDB.Helpers;
using OrderService.Infrastructure.SepidarDB.Mappers;
using OrderService.Infrastructure.SepidarDB.Models;
using OrderService.Infrastructure.SepidarDB.Outbox;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace OrderService.Infrastructure.SepidarDB.Repositories;

/// <summary>
/// Implementation of IOrderRepository for Sepidar database with full CRUD support
/// </summary>
internal sealed class SepidarDbOrderRepository(
	    SepidarDbContext context,
	    IOptions<SepidarDbOptions> options,
	    IOptions<WooQuotationEventOptions> quotationEventOptions,
	    ILogger<SepidarDbOrderRepository> logger,
	    SepidarDbWriteCoordinator writeCoordinator,
	    QuotationEventOutboxStore outboxStore,
	    IQuotationCommissionBrokerRegistrar commissionBrokerRegistrar) : IOrderRepository
{
	private readonly SepidarDbContext _context = context;
	private readonly SepidarDbOptions _options = options.Value;
	private readonly WooQuotationEventOptions _quotationEventOptions = quotationEventOptions.Value;
	private readonly ILogger<SepidarDbOrderRepository> _logger = logger;
	private readonly SepidarDbWriteCoordinator _writeCoordinator = writeCoordinator;
	private readonly QuotationEventOutboxStore _outboxStore = outboxStore;
	private readonly IQuotationCommissionBrokerRegistrar _commissionBrokerRegistrar = commissionBrokerRegistrar;

	public async Task<Order> CreateAsync(
	    Guid? businessReferenceId,
	    string? customerId,
	    string? currencyId,
	    string? saleTypeId,
	    string? stockId,
	    string? addressId,
	    DeliveryMethod? deliveryMethod,
	    PaymentMethod? paymentMethod,
	    double totalAmount,
	    IReadOnlyCollection<OrderItem> items,
	    CancellationToken cancellationToken,
	    string? description = null)
	{
		var orderItems = items.ToArray();
		var quotationSaleTypeProviderId = ResolveQuotationSaleTypeProviderId(
			_options.QuotationSaleTypeId,
			saleTypeId,
			_options.DefaultSaleTypeRef);

		if (_quotationEventOptions.Enabled)
		{
			await _outboxStore.EnsureTableAsync(cancellationToken).ConfigureAwait(false);
		}

		var strategy = _context.Database.CreateExecutionStrategy();
		Models.QuotationEntity entity = null!;
		var lastCreatedItemId = 0;
		var effectiveBasketIdForOutbox = Guid.Empty;
		var quotationCreatedAt = DateTime.Now;

		await strategy.ExecuteAsync(async () =>
		{
			await using var transaction = await _context.Database
				.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
				.ConfigureAwait(false);

			await _writeCoordinator
				.AcquireWriteLockAsync("SepidarDB:SLS.Quotation", cancellationToken)
				.ConfigureAwait(false);

			var quotationId = await _writeCoordinator
				.GetNextIdAsync("SLS.Quotation", "QuotationId", cancellationToken)
				.ConfigureAwait(false);
			var quotationNumber = quotationId;

			var now = DateTime.Now;
			var documentDate = QuotationPersistenceValues.GetDocumentDate(now);
			var fiscalYearRef = await ResolveFiscalYearRefAsync(documentDate, cancellationToken).ConfigureAwait(false);
            var effectiveBasketId = businessReferenceId ?? Guid.NewGuid();
			effectiveBasketIdForOutbox = effectiveBasketId;
			quotationCreatedAt = now;
			entity = new Models.QuotationEntity
			{
				QuotationId = quotationId,
				Number = quotationNumber,
				ExpirationDate = documentDate.AddDays(_options.QuotationExpirationDays > 0 ? _options.QuotationExpirationDays : 30),
				Guid = effectiveBasketId.ToString(),
				Date = documentDate,
				Closed = false,
				// Roadmap Feature 4: null preserves today's behavior (no
				// Description written) for a customer with the template
				// capability off/unconfigured. Defensively truncated here
				// too even though sync already enforces the 255-char limit
				// (PreInvoiceDescriptionTemplateRenderer.MaxLength), since
				// this column's real limit is this service's own contract.
				Description = string.IsNullOrEmpty(description) ? null : Truncate(description, 255),
				CurrencyRef = _options.DefaultCurrencyRef,
				CustomerPartyRef = _options.DefaultCustomerPartyRef,
				SaleTypeRef = quotationSaleTypeProviderId,
				DeliveryLocationRef = _options.DefaultDeliveryLocationRef,
				FiscalYearRef = fiscalYearRef,
				Price = 0,
				PriceInBaseCurrency = 0,
				Discount = 0,
				DiscountInBaseCurrency = 0,
				Addition = 0,
				AdditionInBaseCurrency = 0,
				Tax = 0,
				TaxInBaseCurrency = 0,
				Duty = 0,
				DutyInBaseCurrency = 0,
				NetPriceInBaseCurrency = 0,
				Rate = 1,
				Version = 1,
				Creator = 1,
				CreationDate = now,
				LastModifier = 1,
				LastModificationDate = now
			};

			if (!string.IsNullOrWhiteSpace(customerId))
			{
				var customerProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Customer, customerId);
				if (customerProviderId.HasValue)
				{
					entity.CustomerPartyRef = customerProviderId.Value;
				}
			}

			// The pre-invoice's "آدرس" is the customer's main address, as on a pre-invoice entered in Sepidar.
			// A customer without any address leaves it empty (it is optional).
			if (entity.CustomerPartyRef > 0)
			{
				var partyAddressIds = await _context.Database
					.SqlQuery<int>($@"SELECT TOP 1 PartyAddressId AS Value FROM GNR.PartyAddress WHERE PartyRef = {entity.CustomerPartyRef} ORDER BY IsMain DESC, PartyAddressId")
					.ToListAsync(cancellationToken)
					.ConfigureAwait(false);
				entity.PartyAddressRef = partyAddressIds.Count > 0 ? partyAddressIds[0] : null;
			}

			if (!string.IsNullOrWhiteSpace(currencyId))
			{
				var currencyProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Currency, currencyId);
				if (currencyProviderId.HasValue)
				{
					entity.CurrencyRef = currencyProviderId.Value;
				}
			}

			await _writeCoordinator
				.AcquireWriteLockAsync("SepidarDB:SLS.QuotationItem", cancellationToken)
				.ConfigureAwait(false);

			int rowId = 1;

			foreach (var item in orderItems)
			{
				var quotationItemId = await _writeCoordinator
					.GetNextIdAsync("SLS.QuotationItem", "QuotationItemID", cancellationToken)
					.ConfigureAwait(false);
				var amounts = QuotationPersistenceValues.GetAmounts(item);
				var itemEntity = new Models.QuotationItemEntity
				{
					QuotationItemId = quotationItemId,
					QuotationRef = entity.QuotationId,
					RowId = rowId++,
					ItemRef = _options.DefaultItemRef,
					Quantity = (decimal)item.Quantity,
					Fee = (decimal)item.Fee,
					Price = amounts.Price,
					PriceInBaseCurrency = amounts.Price,
					Discount = amounts.Discount,
					DiscountInBaseCurrency = amounts.Discount,
					Addition = amounts.Addition,
					AdditionInBaseCurrency = amounts.Addition,
					Tax = amounts.Tax,
					TaxInBaseCurrency = amounts.Tax,
					Duty = amounts.Duty,
					DutyInBaseCurrency = amounts.Duty,
					NetPriceInBaseCurrency = amounts.NetPrice,
					Rate = 1,
					Description = item.Description
				};

				// SLS.Quotation has no header description column: the pre-invoice
				// description (with its GATEWAY/PAYMENT_CAPTURED/TRANSACTION_ID
				// markers) is persisted on the first line.
				if (itemEntity.RowId == 1 && !_options.QuotationNoteInExtraData)
				{
					itemEntity.Description = QuotationHeaderDescription.ComposeFirstItem(
						entity.Description,
						itemEntity.Description);
				}

				if (!string.IsNullOrWhiteSpace(item.ItemId))
				{
					var itemProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Item, item.ItemId);
					if (itemProviderId.HasValue)
					{
						itemEntity.ItemRef = itemProviderId.Value;
					}
				}

				// The line's own stock wins, then the order's. A plain Sepidar stock id (the customer's
				// accounting warehouse, e.g. "1") is accepted as well as a business id.
				var lineStockId = string.IsNullOrWhiteSpace(item.StockId) ? stockId : item.StockId;
				if (!string.IsNullOrWhiteSpace(lineStockId))
				{
					var stockProviderId = int.TryParse(lineStockId.Trim(), out var numericStockId) && numericStockId > 0
						? numericStockId
						: BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Stock, lineStockId);
					if (stockProviderId.HasValue)
						itemEntity.StockRef = stockProviderId.Value;
				}

				entity.Items.Add(itemEntity);
				entity.Price += amounts.Price;
				entity.PriceInBaseCurrency += amounts.Price;
				entity.Discount += amounts.Discount;
				entity.DiscountInBaseCurrency += amounts.Discount;
				entity.Addition += amounts.Addition;
				entity.AdditionInBaseCurrency += amounts.Addition;
				entity.Tax += amounts.Tax;
				entity.TaxInBaseCurrency += amounts.Tax;
				entity.Duty += amounts.Duty;
				entity.DutyInBaseCurrency += amounts.Duty;
				entity.NetPriceInBaseCurrency += amounts.NetPrice;
				lastCreatedItemId = quotationItemId;
			}
			_context.Quotations.Add(entity);
			await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
			await _writeCoordinator.SyncQuotationAsync(entity.QuotationId, entity.Number, cancellationToken).ConfigureAwait(false);
			if (entity.Items.Count > 0)
			{
				await _writeCoordinator.SyncQuotationItemAsync(lastCreatedItemId, cancellationToken).ConfigureAwait(false);
			}

			if (_options.QuotationNoteInExtraData && !string.IsNullOrWhiteSpace(entity.Description))
			{
				await _writeCoordinator
					.AcquireWriteLockAsync("SepidarDB:FMK.ExtraData", cancellationToken)
					.ConfigureAwait(false);
				var extraDataId = await _writeCoordinator
					.GetNextIdAsync("FMK.ExtraData", "ExtraDataID", cancellationToken)
					.ConfigureAwait(false);
				_context.ExtraData.Add(new Models.ExtraDataEntity
				{
					ExtraDataId = extraDataId,
					EntityTypeName = Models.ExtraDataEntity.QuotationEntityType,
					EntityRef = entity.QuotationId,
					Note = entity.Description,
					Version = 1
				});
				await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
			}

			await _commissionBrokerRegistrar
				.RegisterConfiguredBrokerAsync(entity.QuotationId, cancellationToken)
				.ConfigureAwait(false);

			await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
		}).ConfigureAwait(false);

		if (_quotationEventOptions.Enabled)
		{
			// Fast path only - best-effort, never fatal. The quotation is
			// already durably committed in Sepidar at this point, so a
			// failure here does not lose the order; it just means this
			// quotation is picked up later by
			// WooQuotationOutboxReconciliationHostedService's read-only pass
			// against Sepidar instead of immediately. See
			// docs/specs/woo-quotation-receipt-flow.md, Stage 5 - this write
			// deliberately does NOT happen in the same transaction/database
			// as the quotation insert above anymore.
			try
			{
				await _outboxStore.TryInsertAsync(new Models.QuotationEventOutboxEntity
				{
					QuotationRef = entity.QuotationId,
					EventId = effectiveBasketIdForOutbox,
					OrderNumber = entity.Number,
					CustomerBusinessId = entity.CustomerPartyRef > 0
						? SepidarBusinessId.Customer(entity.CustomerPartyRef)
						: null,
					Description = entity.Description,
					TotalAmount = (decimal)totalAmount,
					QuotationDate = entity.Date,
					CreatedAt = quotationCreatedAt
				}, cancellationToken).ConfigureAwait(false);
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				_logger.LogWarning(
					ex,
					"Woo quotation event outbox fast-path write failed; reconciliation will pick it up. QuotationRef={QuotationRef}",
					entity.QuotationId);
			}
		}

		return QuotationMapper.ToDomain(entity);
	}

	internal static int ResolveQuotationSaleTypeProviderId(
		string? configuredSaleTypeBusinessId,
		string? requestSaleTypeBusinessId,
		int defaultSaleTypeProviderId)
	{
		var selectedBusinessId = !string.IsNullOrWhiteSpace(configuredSaleTypeBusinessId)
			? configuredSaleTypeBusinessId
			: requestSaleTypeBusinessId;

		if (string.IsNullOrWhiteSpace(selectedBusinessId))
		{
			return defaultSaleTypeProviderId;
		}

		var providerId = BusinessIdGenerator.TryGetProviderId(
			ProviderNames.Sepidar,
			SepidarEntityNames.SaleType,
			selectedBusinessId);

		if (providerId.HasValue)
		{
			return providerId.Value;
		}

		if (!string.IsNullOrWhiteSpace(configuredSaleTypeBusinessId))
		{
			throw new InvalidOperationException(
				"Configured SepidarDB:QuotationSaleTypeId is not a valid Sepidar SaleType business ID.");
		}

		// Preserve the existing fallback behavior for an unknown request value.
		return defaultSaleTypeProviderId;
	}

	private static string Truncate(string value, int maxLength) =>
	    value.Length > maxLength ? value[..maxLength] : value;

	private async Task<int> ResolveFiscalYearRefAsync(DateTime date, CancellationToken cancellationToken)
	{
		var fiscalYear = await _context.FiscalYears
			.Where(year => year.Status == 1 && year.StartDate <= date && year.EndDate >= date)
			.OrderByDescending(year => year.FiscalYearId)
			.FirstOrDefaultAsync(cancellationToken)
			.ConfigureAwait(false);

		return fiscalYear?.FiscalYearId ?? _options.DefaultFiscalYearRef;
	}

	public async Task<Order?> GetAsync(string id, CancellationToken cancellationToken)
	{
		var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Quotation, id);
		if (providerId is null)
		{
			return null;
		}

		var entity = await _context.Quotations
		    .Include(q => q.Items)
		    .FirstOrDefaultAsync(q => q.QuotationId == providerId.Value, cancellationToken);

		return entity is null ? null : QuotationMapper.ToDomain(entity);
	}

	public async Task CloseAsync(Order order, CancellationToken cancellationToken)
	{
		var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Order, order.Id)
			?? throw new NotFoundException("Order", order.Id);

		var entity = await _context.Quotations
			.FirstOrDefaultAsync(q => q.QuotationId == providerId, cancellationToken)
			?? throw new NotFoundException("Order", order.Id);

		entity.Closed = true;
		await _context.SaveChangesAsync(cancellationToken);
	}

	public async Task UnCloseAsync(Order order, CancellationToken cancellationToken)
	{
		var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Order, order.Id)
			?? throw new NotFoundException("Order", order.Id);

		var entity = await _context.Quotations
			.FirstOrDefaultAsync(q => q.QuotationId == providerId, cancellationToken)
			?? throw new NotFoundException("Order", order.Id);

		entity.Closed = false;
		await _context.SaveChangesAsync(cancellationToken);
	}

	public async Task CloseBatchAsync(IReadOnlyCollection<Order> orders, CancellationToken cancellationToken)
	{
		var providerIds = orders
			.Select(o => BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Quotation, o.Id))
			.Where(id => id.HasValue)
			.Select(id => id!.Value)
			.ToList();

		if (providerIds.Count == 0)
			return;

		var entities = await _context.Quotations
			.Where(q => providerIds.Contains(q.QuotationId))
			.ToListAsync(cancellationToken);

		foreach (var entity in entities)
			entity.Closed = true;

		await _context.SaveChangesAsync(cancellationToken);
	}

	public async Task UnCloseBatchAsync(IReadOnlyCollection<Order> orders, CancellationToken cancellationToken)
	{
		var providerIds = orders
			.Select(o => BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Quotation, o.Id))
			.Where(id => id.HasValue)
			.Select(id => id!.Value)
			.ToList();

		if (providerIds.Count == 0)
		{
			return;
		}

		var entities = await _context.Quotations
			.Where(q => providerIds.Contains(q.QuotationId))
			.ToListAsync(cancellationToken);

		foreach (var entity in entities)
		{
			entity.Closed = false;
		}

		await _context.SaveChangesAsync(cancellationToken);
	}

	public Task<Order?> GetByIdAsync(string id, CancellationToken cancellationToken)
		=> GetAsync(id, cancellationToken);

	public Task UpdateAsync(Order order, CancellationToken cancellationToken)
	{
		// Sepidar DB is read-only for updates, use REST API for modifications
		return Task.CompletedTask;
	}
}
