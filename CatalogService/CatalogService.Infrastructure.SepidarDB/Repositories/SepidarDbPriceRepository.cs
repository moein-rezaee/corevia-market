using BusinessIdExtension.Core;
using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.SepidarDB.Data;
using CatalogService.Infrastructure.SepidarDB.Helpers;
using CatalogService.Infrastructure.SepidarDB.Mappers;
using CatalogService.Infrastructure.SepidarDB.Resilience;
using CatalogService.Infrastructure.SepidarDB.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace CatalogService.Infrastructure.SepidarDB.Repositories;

internal sealed class SepidarDbPriceRepository(
	SepidarDbContext context,
	IOptions<SepidarDbOptions> options,
	ISepidarDbRetryPolicy retryPolicy,
	ICurrentFiscalYearResolver fiscalYearResolver) : IPriceRepository
{
	private readonly SepidarDbContext _context = context;
	private readonly SepidarDbOptions _options = options.Value;
	private readonly ISepidarDbRetryPolicy _retryPolicy = retryPolicy;
	private readonly ICurrentFiscalYearResolver _fiscalYearResolver = fiscalYearResolver;

	public Task<IReadOnlyCollection<Price>> GetAllAsync(bool applyCurrentFiscalYear, CancellationToken cancellationToken)
		=> LoadAsync(itemRefs: null, applyCurrentFiscalYear, "SepidarDbPriceRepository.GetAll", cancellationToken);

	public async Task<IReadOnlyCollection<Price>?> GetForItemsAsync(
		IReadOnlyCollection<string> itemIds,
		bool applyCurrentFiscalYear,
		CancellationToken cancellationToken)
	{
		var itemRefs = new List<int>(itemIds.Count);
		foreach (var itemId in itemIds)
		{
			var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Item, itemId);
			if (providerId is null)
			{
				return null;
			}

			itemRefs.Add(providerId.Value);
		}

		return await LoadAsync(itemRefs, applyCurrentFiscalYear, "SepidarDbPriceRepository.GetForItems", cancellationToken).ConfigureAwait(false);
	}

	private async Task<IReadOnlyCollection<Price>> LoadAsync(
		IReadOnlyCollection<int>? itemRefs,
		bool applyCurrentFiscalYear,
		string operation,
		CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var currentFiscalYear = applyCurrentFiscalYear
				? await _fiscalYearResolver.ResolveAsync(token).ConfigureAwait(false)
				: null;

			var query = _context.PriceNoteItems
				.Include(p => p.PriceNote)
				.Include(p => p.SaleType)
				.Include(p => p.Item)
				.Include(p => p.Unit)
				.Include(p => p.Currency)
				.Include(p => p.CustomerGrouping)
				.AsQueryable();

			if (itemRefs is not null)
			{
				query = query.Where(p => itemRefs.Contains(p.ItemRef));
			}

			// Only an upper bound, deliberately (owner decision, 2026-09-09,
			// live SKU 20491376/86/96/406, confirmed against Sepidar's own
			// accounting behavior): a price note is not scoped to the fiscal
			// year it was entered in - a price set once stays the item's
			// current price until a newer note replaces it, the same way a
			// price tag does not expire on New Year's Day. Sepidar's own UI
			// still reports that same note as the item's current price long
			// after the fiscal year it was dated in has ended, so filtering
			// it out here was wrong, not the accounting data. The upper bound
			// is kept for the one case it legitimately guards: a note dated
			// after the current fiscal year (scheduled for a future year)
			// has not taken effect yet and must not be used early.
			if (currentFiscalYear is not null)
			{
				query = query.Where(p => p.PriceNote != null && p.PriceNote.Date <= currentFiscalYear.EndDate);
			}

			var entities = await query
				.OrderBy(p => p.PriceNoteItemId)
				.ToListAsync(token)
				.ConfigureAwait(false);

			// Per-customer setting (Consul catalog/apply-current-fiscal-year):
			// when it's off, applyCurrentFiscalYear is false here and the
			// WHERE above never runs, so entities can include a row whose
			// PriceNote failed to load (a genuinely orphaned PriceNoteItem) -
			// such a row has no date to rank by and must not crash this call,
			// so it is dropped rather than trusted.
			//
			// Because the upper bound above can now let through every price
			// note an Item+SaleType has ever had (not just one fiscal year's
			// worth), only the most recent one per Item+SaleType is the
			// current price. Callers (e.g. a price-resolution consumer) take the
			// first entry matching a given SaleTypeId, so this must already
			// be reduced to one row per Item+SaleType here rather than left
			// for the caller to sort out.
			var latestPerItemAndSaleType = entities
				.Where(p => p.PriceNote is not null)
				.GroupBy(p => (p.ItemRef, p.SaleTypeRef))
				.Select(group => group
					.OrderByDescending(p => p.PriceNote!.Date)
					.ThenByDescending(p => p.PriceNoteItemId)
					.First());

			return (IReadOnlyCollection<Price>)PriceMapper.ToDomain(latestPerItemAndSaleType);
		}, operation, cancellationToken);
	}

	public Task<IReadOnlyCollection<Price>> GetAllLiveAsync(CancellationToken cancellationToken)
		=> GetAllAsync(applyCurrentFiscalYear: false, cancellationToken);

	public async Task<PagedResult<Price>> GetPagedAsync(
		PriceFilter filter,
		PriceSort sort,
		int pageNumber,
		int pageSize,
		CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var query = _context.PriceNoteItems
				.Include(p => p.SaleType)
				.Include(p => p.Item)
				.Include(p => p.Unit)
				.Include(p => p.Currency)
				.Include(p => p.CustomerGrouping)
				.AsQueryable();

			// Apply filters
			if (!string.IsNullOrWhiteSpace(filter.SaleTypeId))
			{
				var saleTypeProviderId = BusinessIdGenerator.TryGetProviderId(
					ProviderNames.Sepidar,
					SepidarEntityNames.SaleType,
					filter.SaleTypeId);

				if (saleTypeProviderId.HasValue)
				{
					query = query.Where(p => p.SaleTypeRef == saleTypeProviderId.Value);
				}
			}

			if (!string.IsNullOrWhiteSpace(filter.ItemId))
			{
				var itemProviderId = BusinessIdGenerator.TryGetProviderId(
					ProviderNames.Sepidar,
					SepidarEntityNames.Item,
					filter.ItemId);

				if (itemProviderId.HasValue)
				{
					query = query.Where(p => p.ItemRef == itemProviderId.Value);
				}
			}

			// Apply sorting
			query = ApplySorting(query, sort);

			var totalCount = await query.CountAsync(token);

			var entities = await query
				.Skip((pageNumber - 1) * pageSize)
				.Take(pageSize)
				.ToListAsync(token);

			var prices = PriceMapper.ToDomain(entities);

			return new PagedResult<Price>(prices, pageNumber, pageSize, totalCount);
		}, "SepidarDbPriceRepository.GetPaged", cancellationToken);
	}

	public async Task<Price?> GetByIdAsync(string id, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Price, id);
			if (providerId is null)
			{
				return null;
			}

			var entity = await _context.PriceNoteItems
				.Include(p => p.SaleType)
				.Include(p => p.Item)
				.Include(p => p.Unit)
				.Include(p => p.Currency)
				.Include(p => p.CustomerGrouping)
				.Where(p => p.PriceNoteItemId == providerId.Value)
				.FirstOrDefaultAsync(token);

			if (entity is null)
			{
				return null;
			}

			return PriceMapper.ToDomain(entity);
		}, "SepidarDbPriceRepository.GetById", cancellationToken);
	}

	private static IQueryable<Models.PriceNoteItemEntity> ApplySorting(
		IQueryable<Models.PriceNoteItemEntity> query,
		PriceSort sort)
	{
		return sort.Field switch
		{
			PriceSortField.Fee => sort.Direction == SortDirection.Asc
				? query.OrderBy(p => p.Fee)
				: query.OrderByDescending(p => p.Fee),
			_ => query.OrderBy(p => p.PriceNoteItemId)
		};
	}
}
