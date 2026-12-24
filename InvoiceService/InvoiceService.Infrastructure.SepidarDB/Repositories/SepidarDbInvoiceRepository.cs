using BusinessIdExtension.Core;
using ErrorHandling.Core.Exceptions;
using InvoiceService.Domain.Entities;
using InvoiceService.Domain.Ports;
using InvoiceService.Domain.Policies;
using InvoiceService.Infrastructure.SepidarDB.Data;
using InvoiceService.Infrastructure.SepidarDB.Mappers;
using InvoiceService.Infrastructure.SepidarDB.Numbering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;
using System.Data;

namespace InvoiceService.Infrastructure.SepidarDB.Repositories;

internal sealed class SepidarDbInvoiceRepository : IInvoiceRepository
{
	private readonly SepidarDbContext _context;
	private readonly SepidarDbOptions _options;
	private readonly ILogger<SepidarDbInvoiceRepository> _logger;
	private readonly SepidarDbWriteCoordinator _writeCoordinator;

	public SepidarDbInvoiceRepository(
	    SepidarDbContext context,
	    IOptions<SepidarDbOptions> options,
	    ILogger<SepidarDbInvoiceRepository> logger,
	    SepidarDbWriteCoordinator writeCoordinator)
	{
		_context = context;
		_options = options.Value;
		_logger = logger;
		_writeCoordinator = writeCoordinator;
	}

	public Task RefreshAsync(CancellationToken cancellationToken)
	{
		_context.ChangeTracker.Clear();
		return Task.CompletedTask;
	}

	public async Task<Invoice> CreateAsync(Invoice draft, CancellationToken cancellationToken)
	{
		var entity = new Models.InvoiceEntity
		{
			Guid = System.Guid.NewGuid().ToString(),
			Number = 0,
			CustomerRealName = string.Empty,
			CustomerRealNameEn = string.Empty,
			Date = SepidarDocumentDatePolicy.Normalize(draft.Date ?? DateTime.Now),
			CustomerRef = 1,
			CurrencyRef = 1,
			SLRef = 1,
			DeliveryLocationRef = 1,
			SaleTypeRef = 1,
			Price = draft.Price,
			PriceInBaseCurrency = draft.Price,
			Tax = draft.Tax,
			TaxInBaseCurrency = draft.Tax,
			Duty = draft.Duty,
			DutyInBaseCurrency = draft.Duty,
			Discount = draft.Discount,
			DiscountInBaseCurrency = draft.Discount,
			Addition = draft.Addition,
			AdditionInBaseCurrency = draft.Addition,
			NetPrice = draft.NetPrice,
			NetPriceInBaseCurrency = draft.NetPrice ?? 0,
			Rate = draft.Rate ?? 1,
			StateRef = draft.StatusCode == 0 ? 1 : draft.StatusCode,
			AdditionFactorVatEffective = 0,
			AdditionFactorInBaseCurrencyVatEffective = 0,
			AdditionFactorVatIneffective = 0,
			AdditionFactorInBaseCurrencyVatIneffective = 0,
			Version = 1,
			Creator = 1,
			CreationDate = DateTime.Now,
			LastModifier = 1,
			LastModificationDate = DateTime.Now,
			FiscalYearRef = 1,
			ShouldControlCustomerCredit = false,
			SettlementType = 1
		};

		if (!string.IsNullOrWhiteSpace(draft.CustomerId))
		{
			var customerProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Customer, draft.CustomerId);
			if (customerProviderId.HasValue)
			{
				entity.CustomerRef = customerProviderId.Value;
			}
		}

		if (!string.IsNullOrWhiteSpace(draft.CurrencyId))
		{
			var currencyProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Currency, draft.CurrencyId);
			if (currencyProviderId.HasValue)
			{
				entity.CurrencyRef = currencyProviderId.Value;
			}
		}

		if (!string.IsNullOrWhiteSpace(draft.SaleTypeId))
		{
			var saleTypeProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.SaleType, draft.SaleTypeId);
			if (saleTypeProviderId.HasValue)
			{
				entity.SaleTypeRef = saleTypeProviderId.Value;
			}
		}

		if (!string.IsNullOrWhiteSpace(draft.QuotationId))
		{
				var quotationProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Quotation, draft.QuotationId);
			if (quotationProviderId.HasValue)
			{
				entity.QuotationRef = quotationProviderId.Value;
			}
		}

		if (!string.IsNullOrWhiteSpace(draft.OrderId))
		{
			var orderProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Order, draft.OrderId);
			if (orderProviderId.HasValue)
			{
				entity.OrderRef = orderProviderId.Value;
			}
		}

		foreach (var item in draft.Items)
		{
			var itemEntity = new Models.InvoiceItemEntity
			{
				Guid = System.Guid.NewGuid().ToString(),
				ItemTitle = item.ItemTitle,
				ItemRef = 1,
				Quantity = item.Quantity,
				Fee = item.Fee,
				Price = item.Price,
				PriceInBaseCurrency = item.Price,
				Discount = item.Discount,
				DiscountInBaseCurrency = item.Discount,
				PriceInfoDiscountRate = 0,
				PriceInfoPriceDiscount = 0,
				PriceInfoPercentDiscount = 0,
				CustomerDiscount = 0,
				CustomerDiscountRate = 0,
				AggregateAmountDiscountRate = 0,
				AggregateAmountPriceDiscount = 0,
				AggregateAmountPercentDiscount = 0,
				Tax = item.Tax,
				TaxInBaseCurrency = item.Tax,
				Duty = item.Duty,
				DutyInBaseCurrency = item.Duty,
				Addition = item.Addition,
				AdditionInBaseCurrency = item.Addition,
				NetPrice = item.NetPrice,
				NetPriceInBaseCurrency = item.NetPrice,
				Rate = 1,
				AdditionFactorVatEffective = 0,
				AdditionFactorInBaseCurrencyVatEffective = 0,
				AdditionFactorVatIneffective = 0,
				AdditionFactorInBaseCurrencyVatIneffective = 0,
				TaxPayerCurrencyPurchaseRate = 0
			};

			if (!string.IsNullOrWhiteSpace(item.ItemId))
			{
				var itemProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Item, item.ItemId);
				if (itemProviderId.HasValue)
				{
					itemEntity.ItemRef = itemProviderId.Value;
				}
			}

			entity.Items.Add(itemEntity);
		}

		await using var transaction = await _context.Database
			.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
			.ConfigureAwait(false);
		await _writeCoordinator.AcquireWriteLockAsync("SepidarDB:SLS.Invoice", cancellationToken).ConfigureAwait(false);
		entity.InvoiceId = await _writeCoordinator.GetNextIdAsync("SLS.Invoice", "InvoiceId", cancellationToken).ConfigureAwait(false);
	entity.Number = await GetNextInvoiceNumberAsync(entity.FiscalYearRef.GetValueOrDefault(1), cancellationToken).ConfigureAwait(false);
		var rowId = 1;
		foreach (var item in entity.Items)
		{
			item.InvoiceItemId = await _writeCoordinator.GetNextIdAsync("SLS.InvoiceItem", "InvoiceItemID", cancellationToken).ConfigureAwait(false);
			item.InvoiceRef = entity.InvoiceId;
			item.RowId ??= rowId++;
		}
		_context.Invoices.Add(entity);
		await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
		await _writeCoordinator.SyncInvoiceAsync(entity.InvoiceId, entity.Number.Value, cancellationToken).ConfigureAwait(false);
		foreach (var item in entity.Items)
		{
			await _writeCoordinator.SyncInvoiceItemAsync(item.InvoiceItemId, cancellationToken).ConfigureAwait(false);
		}
		await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

		return InvoiceMapper.ToDomain(entity);
	}

	public async Task<IReadOnlyCollection<Invoice>> CreateBatchAsync(IReadOnlyCollection<Invoice> drafts, CancellationToken cancellationToken)
	{
		var result = new List<Invoice>();

		foreach (var draft in drafts)
		{
			var invoice = await CreateAsync(draft, cancellationToken);
			result.Add(invoice);
		}

		return result;
	}

	public async Task<Invoice> CreateBasedOnQuotationAsync(string quotationId, CancellationToken cancellationToken)
	{
		var quotationProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Quotation, quotationId);
		if (!quotationProviderId.HasValue)
		{
			throw new NotFoundException("Quotation", quotationId);
		}

		var strategy = _context.Database.CreateExecutionStrategy();
		Models.InvoiceEntity created = null!;

		await strategy.ExecuteAsync(async () =>
		{
			await using var transaction = await _context.Database
				.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
				.ConfigureAwait(false);

			await _writeCoordinator
				.AcquireWriteLockAsync($"SepidarDB:SLS.Invoice:Quotation:{quotationProviderId.Value}", cancellationToken)
				.ConfigureAwait(false);

			var existing = await _context.Invoices
				.Include(i => i.Items)
				.FirstOrDefaultAsync(i => i.QuotationRef == quotationProviderId.Value, cancellationToken)
				.ConfigureAwait(false);
			if (existing is not null)
			{
				created = existing;
				await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
				return;
			}

			var quotation = await LoadQuotationAsync(quotationProviderId.Value, cancellationToken).ConfigureAwait(false)
				?? throw new NotFoundException("Quotation", quotationId);
			var quotationItems = await LoadQuotationItemsAsync(quotationProviderId.Value, cancellationToken).ConfigureAwait(false);
			if (quotationItems.Count == 0)
			{
				throw new BadRequestException("Quotation must contain at least one item.", "QuotationItemsRequired");
			}

			await _writeCoordinator.AcquireWriteLockAsync("SepidarDB:SLS.Invoice", cancellationToken).ConfigureAwait(false);
			var invoiceId = await _writeCoordinator.GetNextIdAsync("SLS.Invoice", "InvoiceId", cancellationToken).ConfigureAwait(false);
			var invoiceNumber = await GetNextInvoiceNumberAsync(quotation.FiscalYearRef, cancellationToken).ConfigureAwait(false);
			var now = DateTime.Now;
			var description = string.Join(" | ", quotationItems
				.Select(i => i.Description)
				.Where(value => !string.IsNullOrWhiteSpace(value))
				.Distinct(StringComparer.Ordinal)
				.Take(5));

			created = new Models.InvoiceEntity
			{
				InvoiceId = invoiceId,
				Number = invoiceNumber,
				Description = string.IsNullOrWhiteSpace(description) ? null : description,
				Date = SepidarDocumentDatePolicy.Normalize(quotation.Date),
				QuotationRef = quotation.QuotationId,
				// A quotation created without an order has no valid DST.Order reference.
				// Keep the optional FK null instead of treating the quotation id as an order id.
				OrderRef = null,
				CustomerRef = quotation.CustomerPartyRef,
				CustomerRealName = quotation.CustomerRealName ?? string.Empty,
				CustomerRealNameEn = quotation.CustomerRealNameEn ?? quotation.CustomerRealName ?? string.Empty,
				CurrencyRef = quotation.CurrencyRef,
				SLRef = 1,
				DeliveryLocationRef = quotation.DeliveryLocationRef,
				SaleTypeRef = quotation.SaleTypeRef,
				AddressRef = quotation.PartyAddressRef,
				Price = Convert.ToDouble(quotation.Price),
				PriceInBaseCurrency = Convert.ToDouble(quotation.PriceInBaseCurrency),
				Discount = Convert.ToDouble(quotation.Discount ?? 0),
				DiscountInBaseCurrency = Convert.ToDouble(quotation.DiscountInBaseCurrency ?? 0),
				Addition = Convert.ToDouble(quotation.Addition ?? 0),
				AdditionInBaseCurrency = Convert.ToDouble(quotation.AdditionInBaseCurrency ?? 0),
				Tax = Convert.ToDouble(quotation.Tax ?? 0),
				TaxInBaseCurrency = Convert.ToDouble(quotation.TaxInBaseCurrency ?? 0),
				Duty = Convert.ToDouble(quotation.Duty ?? 0),
				DutyInBaseCurrency = Convert.ToDouble(quotation.DutyInBaseCurrency ?? 0),
				AdditionFactorVatEffective = Convert.ToDouble(quotation.AdditionFactorVatEffective),
				AdditionFactorInBaseCurrencyVatEffective = Convert.ToDouble(quotation.AdditionFactorInBaseCurrencyVatEffective),
				AdditionFactorVatIneffective = Convert.ToDouble(quotation.AdditionFactorVatIneffective),
				AdditionFactorInBaseCurrencyVatIneffective = Convert.ToDouble(quotation.AdditionFactorInBaseCurrencyVatIneffective),
				NetPriceInBaseCurrency = Convert.ToDouble(quotation.NetPriceInBaseCurrency),
				Rate = Convert.ToDouble(quotation.Rate == 0 ? 1 : quotation.Rate),
				StateRef = 1,
				Version = 1,
				Creator = 1,
				CreationDate = now,
				LastModifier = 1,
				LastModificationDate = now,
				FiscalYearRef = quotation.FiscalYearRef,
				ShouldControlCustomerCredit = false,
				SettlementType = 1,
				Guid = Guid.NewGuid().ToString()
			};

			var rowId = 1;
			foreach (var item in quotationItems)
			{
				var invoiceItemId = await _writeCoordinator.GetNextIdAsync("SLS.InvoiceItem", "InvoiceItemID", cancellationToken).ConfigureAwait(false);
				created.Items.Add(new Models.InvoiceItemEntity
				{
					InvoiceItemId = invoiceItemId,
					InvoiceRef = invoiceId,
					RowId = rowId++,
					ItemRef = item.ItemRef,
					TracingRef = item.TracingRef,
					StockRef = item.StockRef,
					Quantity = Convert.ToDouble(item.Quantity),
					SecondaryQuantity = item.SecondaryQuantity.HasValue ? Convert.ToDouble(item.SecondaryQuantity.Value) : null,
					Fee = Convert.ToDouble(item.Fee),
					Price = Convert.ToDouble(item.Price),
					PriceInBaseCurrency = Convert.ToDouble(item.PriceInBaseCurrency),
					Discount = Convert.ToDouble(item.Discount),
					DiscountInBaseCurrency = Convert.ToDouble(item.DiscountInBaseCurrency),
					PriceInfoDiscountRate = Convert.ToDouble(item.PriceInfoDiscountRate),
					PriceInfoPriceDiscount = Convert.ToDouble(item.PriceInfoPriceDiscount),
					PriceInfoPercentDiscount = Convert.ToDouble(item.PriceInfoPercentDiscount),
					CustomerDiscount = Convert.ToDouble(item.CustomerDiscount),
					CustomerDiscountRate = Convert.ToDouble(item.CustomerDiscountRate),
					AggregateAmountDiscountRate = Convert.ToDouble(item.AggregateAmountDiscountRate),
					AggregateAmountPriceDiscount = Convert.ToDouble(item.AggregateAmountPriceDiscount),
					AggregateAmountPercentDiscount = Convert.ToDouble(item.AggregateAmountPercentDiscount),
					Addition = Convert.ToDouble(item.Addition ?? 0),
					AdditionInBaseCurrency = Convert.ToDouble(item.AdditionInBaseCurrency ?? 0),
					Tax = Convert.ToDouble(item.Tax ?? 0),
					TaxInBaseCurrency = Convert.ToDouble(item.TaxInBaseCurrency ?? 0),
					Duty = Convert.ToDouble(item.Duty ?? 0),
					DutyInBaseCurrency = Convert.ToDouble(item.DutyInBaseCurrency ?? 0),
					AdditionFactorVatEffective = Convert.ToDouble(item.AdditionFactorVatEffective),
					AdditionFactorInBaseCurrencyVatEffective = Convert.ToDouble(item.AdditionFactorInBaseCurrencyVatEffective),
					AdditionFactorVatIneffective = Convert.ToDouble(item.AdditionFactorVatIneffective),
					AdditionFactorInBaseCurrencyVatIneffective = Convert.ToDouble(item.AdditionFactorInBaseCurrencyVatIneffective),
					NetPriceInBaseCurrency = Convert.ToDouble(item.NetPriceInBaseCurrency),
					Rate = Convert.ToDouble(item.Rate == 0 ? 1 : item.Rate),
					QuotationItemRef = item.QuotationItemId,
					Description = item.Description,
					DescriptionEn = item.Description
				});
			}

			_context.Invoices.Add(created);
			await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
			await _writeCoordinator.SyncInvoiceAsync(created.InvoiceId, created.Number!.Value, cancellationToken).ConfigureAwait(false);
			foreach (var item in created.Items)
			{
				await _writeCoordinator.SyncInvoiceItemAsync(item.InvoiceItemId, cancellationToken).ConfigureAwait(false);
			}
			await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
		}).ConfigureAwait(false);

		_logger.LogInformation("Created or reused Sepidar invoice {InvoiceId} from quotation {QuotationId}", created.InvoiceId, quotationProviderId.Value);
		return InvoiceMapper.ToDomain(created);
	}

	private async Task<int> GetNextInvoiceNumberAsync(int fiscalYearRef, CancellationToken cancellationToken)
	{
		await _writeCoordinator
			.AcquireWriteLockAsync($"SepidarDB:SLS.Invoice:Numbering:FiscalYear:{fiscalYearRef}", cancellationToken)
			.ConfigureAwait(false);

		var currentMaximum = await _context.Database
			.SqlQuery<int>($"SELECT COALESCE(MAX(Number), 0) AS Value FROM SLS.Invoice WITH (UPDLOCK, HOLDLOCK) WHERE FiscalYearRef = {fiscalYearRef}")
			.SingleAsync(cancellationToken)
			.ConfigureAwait(false);

		return SepidarDocumentNumbering.NextNumber(currentMaximum);
	}

	private async Task<Models.QuotationSnapshot?> LoadQuotationAsync(int quotationId, CancellationToken cancellationToken)
	{
		return await _context.Quotations.FromSqlInterpolated($"""
			SELECT QuotationId,Number,Date,CurrencyRef,CustomerPartyRef,CustomerRealName,CustomerRealName_En,
				PartyAddressRef,SaleTypeRef,DeliveryLocationRef,Price,PriceInBaseCurrency,Discount,DiscountInBaseCurrency,
				Addition,AdditionInBaseCurrency,Tax,TaxInBaseCurrency,Duty,DutyInBaseCurrency,
				AdditionFactor_VatEffective,
				AdditionFactorInBaseCurrency_VatEffective,
				AdditionFactor_VatIneffective,
				AdditionFactorInBaseCurrency_VatIneffective,
				NetPriceInBaseCurrency,Rate,Version,Creator,CreationDate,LastModifier,LastModificationDate,FiscalYearRef
			FROM SLS.Quotation WHERE QuotationId = {quotationId}
			""").AsNoTracking().SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);
	}

	private async Task<IReadOnlyList<Models.QuotationItemSnapshot>> LoadQuotationItemsAsync(int quotationId, CancellationToken cancellationToken)
	{
		return await _context.QuotationItems.FromSqlInterpolated($"""
			SELECT QuotationItemID AS QuotationItemId,QuotationRef,RowID AS RowId,ItemRef,TracingRef,StockRef,Quantity,SecondaryQuantity,
				Fee,Price,PriceInBaseCurrency,Discount,DiscountInBaseCurrency,PriceInfoDiscountRate,PriceInfoPriceDiscount,
				PriceInfoPercentDiscount,CustomerDiscount,CustomerDiscountRate,AggregateAmountDiscountRate,
				AggregateAmountPriceDiscount,AggregateAmountPercentDiscount,Addition,AdditionInBaseCurrency,Tax,TaxInBaseCurrency,
				Duty,DutyInBaseCurrency,AdditionFactor_VatEffective AS AdditionFactorVatEffective,
				AdditionFactorInBaseCurrency_VatEffective AS AdditionFactorInBaseCurrencyVatEffective,
				AdditionFactor_VatIneffective AS AdditionFactorVatIneffective,
				AdditionFactorInBaseCurrency_VatIneffective AS AdditionFactorInBaseCurrencyVatIneffective,
				NetPriceInBaseCurrency,Rate,Description
			FROM SLS.QuotationItem WHERE QuotationRef = {quotationId} ORDER BY RowID
			""").AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
	}

	public async Task<Invoice?> GetByIdAsync(string id, CancellationToken cancellationToken)
	{
		var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Invoice, id);
		if (providerId is null)
		{
			return null;
		}

		var entity = await _context.Invoices
		    .Include(i => i.Items)
		    .FirstOrDefaultAsync(i => i.InvoiceId == providerId.Value, cancellationToken);

		return entity is null ? null : InvoiceMapper.ToDomain(entity);
	}

	public async Task<Invoice?> GetByIdWithItemsAsync(string id, CancellationToken cancellationToken)
	{
		return await GetByIdAsync(id, cancellationToken);
	}

	public async Task<IReadOnlyCollection<Invoice>> GetAllAsync(CancellationToken cancellationToken)
	{
		var entities = await _context.Invoices
		    .Include(i => i.Items)
		    .OrderByDescending(i => i.Date)
		    .ToListAsync(cancellationToken);

		return InvoiceMapper.ToDomain(entities);
	}

	public async Task<(IReadOnlyCollection<Invoice> Items, int TotalCount)> GetPagedAsync(
	    string? customerId,
	    string? orderId,
	    bool? isPaid,
	    DateTimeOffset? fromDate,
	    DateTimeOffset? toDate,
	    int pageNumber,
	    int pageSize,
	    CancellationToken cancellationToken)
	{
		var query = _context.Invoices.AsQueryable();

		// Filter by customerId
		if (!string.IsNullOrWhiteSpace(customerId))
		{
			var customerProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Customer, customerId);
			if (customerProviderId.HasValue)
			{
				query = query.Where(i => i.CustomerRef == customerProviderId.Value);
			}
			else
			{
				return (Array.Empty<Invoice>(), 0);
			}
		}

		// Filter by orderId
		if (!string.IsNullOrWhiteSpace(orderId))
		{
			var orderProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Order, orderId);
			if (orderProviderId.HasValue)
			{
				query = query.Where(i => i.OrderRef == orderProviderId.Value);
			}
			else
			{
				return (Array.Empty<Invoice>(), 0);
			}
		}

		// Filter by date range
		if (fromDate.HasValue)
		{
			var fromDateTime = fromDate.Value.DateTime;
			query = query.Where(i => i.Date >= fromDateTime);
		}

		if (toDate.HasValue)
		{
			var toDateTime = toDate.Value.DateTime;
			query = query.Where(i => i.Date <= toDateTime);
		}

		var totalCount = await query.CountAsync(cancellationToken);

		var entities = await query
		    .Include(i => i.Items)
		    .OrderByDescending(i => i.Date)
		    .Skip((pageNumber - 1) * pageSize)
		    .Take(pageSize)
		    .ToListAsync(cancellationToken);

		var invoices = InvoiceMapper.ToDomain(entities);

		// Note: isPaid filtering is not supported at DB level as it requires receipt data
		// This would need a join with TRS.Receipt table to determine payment status
		if (isPaid.HasValue)
		{
			_logger.LogWarning("isPaid filtering is not fully supported in SepidarDB provider, returning all results");
		}

		return (invoices, totalCount);
	}

	public Task<(IReadOnlyCollection<Invoice> Items, int TotalCount)> GetPagedFromCacheAsync(
	    string? customerId,
	    string? orderId,
	    bool? isPaid,
	    DateTimeOffset? fromDate,
	    DateTimeOffset? toDate,
	    int pageNumber,
	    int pageSize,
	    CancellationToken cancellationToken)
	{
		// SepidarDB provider reads directly from database, not from cache
		// Delegate to GetPagedAsync
		return GetPagedAsync(customerId, orderId, isPaid, fromDate, toDate, pageNumber, pageSize, cancellationToken);
	}
}
