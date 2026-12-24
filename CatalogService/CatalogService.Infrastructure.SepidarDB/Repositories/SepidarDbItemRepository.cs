using BusinessIdExtension.Core;
using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.SepidarDB.Data;
using CatalogService.Infrastructure.SepidarDB.Mappers;
using CatalogService.Infrastructure.SepidarDB.Resilience;
using CatalogService.Infrastructure.SepidarDB.Services;
using ErrorHandling.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;
using System.Linq;
using System.Text.RegularExpressions;

namespace CatalogService.Infrastructure.SepidarDB.Repositories;

internal sealed class SepidarDbItemRepository(
	SepidarDbContext context,
	IOptions<SepidarDbOptions> options,
	ISepidarDbRetryPolicy retryPolicy,
	ICurrentFiscalYearResolver fiscalYearResolver,
	ILogger<SepidarDbItemRepository> logger) : IItemRepository
{
	// Sepidar column identifiers are plain ASCII words (PropertyAmount1..10, etc.) -
	// this is not a general SQL-escaping story, it is a hard allow-list so a
	// customer-configured field name can never become a raw-SQL injection vector.
	private static readonly Regex StockSourceFieldPattern = new("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);
	private static readonly Regex StockSourceTablePattern = new("^[A-Za-z_][A-Za-z0-9_]*(\\.[A-Za-z_][A-Za-z0-9_]*)?$", RegexOptions.Compiled);

	private const int MaxTargetedCodeMatches = 25;

	private readonly SepidarDbContext _context = context;
	private readonly SepidarDbOptions _options = options.Value;
	private readonly ISepidarDbRetryPolicy _retryPolicy = retryPolicy;
	private readonly ICurrentFiscalYearResolver _fiscalYearResolver = fiscalYearResolver;
	private readonly ILogger<SepidarDbItemRepository> _logger = logger;
	private readonly string? _stockSourceField = ValidateStockSourceField(options.Value.StockSourceField);
	private readonly string? _stockSourceTable = ValidateStockSourceTable(options.Value.StockSourceTable, !string.IsNullOrWhiteSpace(options.Value.StockSourceField));
	private readonly string? _stockSourceItemIdColumn = ValidateStockSourceItemIdColumn(options.Value.StockSourceItemIdColumn, !string.IsNullOrWhiteSpace(options.Value.StockSourceField));

	private static string? ValidateStockSourceField(string? field)
	{
		if (string.IsNullOrWhiteSpace(field))
		{
			return null;
		}

		var trimmed = field.Trim();
		if (!StockSourceFieldPattern.IsMatch(trimmed))
		{
			throw new InvalidOperationException(
				$"SepidarDb:StockSourceField ('{field}') is not a valid column identifier. " +
				"Only letters, digits, and underscores are allowed, and it must not start with a digit.");
		}

		return trimmed;
	}

	private static string? ValidateStockSourceTable(string? table, bool required)
	{
		if (string.IsNullOrWhiteSpace(table))
		{
			if (!required)
			{
				return null;
			}

			throw new InvalidOperationException("SepidarDb:StockSourceTable is required when StockSourceField is configured.");
		}

		var trimmed = table.Trim();
		if (!StockSourceTablePattern.IsMatch(trimmed))
		{
			throw new InvalidOperationException(
				$"SepidarDb:StockSourceTable ('{table}') is not a valid table identifier. " +
				"Use an optional schema and table name containing only letters, digits, and underscores.");
		}

		return string.Join(".", trimmed.Split('.').Select(part => $"[{part}]"));
	}

	private static string? ValidateStockSourceItemIdColumn(string? column, bool required)
	{
		if (string.IsNullOrWhiteSpace(column))
		{
			if (!required)
			{
				return null;
			}

			throw new InvalidOperationException("SepidarDb:StockSourceItemIdColumn is required when StockSourceField is configured.");
		}

		return $"[{ValidateStockSourceField(column)!}]";
	}

	public async Task<IReadOnlyCollection<Item>> GetAllAsync(string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var entities = await _context.Items
				.Include(i => i.PrimaryUnit)
				.Include(i => i.SecondaryUnit)
				.Include(i => i.SaleGroup)
				.Include(i => i.CodingGroup)
				.Include(i => i.PurchaseGroup)
				.OrderBy(i => i.ItemId)
				.ToListAsync(token);

			var currentFiscalYear = applyCurrentFiscalYear
				? await _fiscalYearResolver.ResolveAsync(token).ConfigureAwait(false)
				: null;
			var inventoryByItemRef = currentFiscalYear is null
				? await LoadInventoryByItemAndStockAsync(token).ConfigureAwait(false)
				: await LoadInventoryByFiscalYearAsync(currentFiscalYear.FiscalYearId, token).ConfigureAwait(false);

			var selectedStockRef = TryResolveProviderStockId(stockId);
			var stockFieldOverrides = await LoadStockFieldOverridesAsync(token).ConfigureAwait(false);
			return (IReadOnlyCollection<Item>)[.. entities.Select(entity => ToDomainWithInventory(entity, inventoryByItemRef, selectedStockRef, stockFieldOverrides, _stockSourceField is not null))];
		}, "SepidarDbItemRepository.GetAll", cancellationToken);
	}

	public async Task<IReadOnlyCollection<Item>?> FindByCodeAsync(string code, string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken)
	{
		var trimmedCode = code?.Trim();
		if (string.IsNullOrEmpty(trimmedCode))
		{
			return null;
		}

		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var entities = await _context.Items
				.Include(i => i.PrimaryUnit)
				.Include(i => i.SecondaryUnit)
				.Include(i => i.SaleGroup)
				.Include(i => i.CodingGroup)
				.Include(i => i.PurchaseGroup)
				.Where(i => i.Code.Contains(trimmedCode))
				.OrderBy(i => i.ItemId)
				.ToListAsync(token);

			// A broad fragment (e.g. "1") matches too many rows for per-item reads to beat the
			// bulk read; let the caller use the full path for it.
			if (entities.Count > MaxTargetedCodeMatches)
			{
				return null;
			}

			var itemIds = entities.Select(entity => entity.ItemId).ToArray();
			var currentFiscalYear = applyCurrentFiscalYear
				? await _fiscalYearResolver.ResolveAsync(token).ConfigureAwait(false)
				: null;
			var inventoryByItemRef = new Dictionary<int, IReadOnlyCollection<(int StockRef, decimal Quantity)>>();
			foreach (var itemId in itemIds)
			{
				var rows = currentFiscalYear is null
					? await LoadInventoryByItemAndStockAsync(itemId, token).ConfigureAwait(false)
					: await LoadInventoryByItemAndStockAsync(itemId, currentFiscalYear.FiscalYearId, token).ConfigureAwait(false);
				foreach (var row in rows)
				{
					inventoryByItemRef[row.Key] = row.Value;
				}
			}

			var selectedStockRef = TryResolveProviderStockId(stockId);
			var stockFieldOverrides = new Dictionary<int, decimal?>();
			foreach (var itemId in itemIds)
			{
				var value = await LoadStockFieldOverrideAsync(itemId, token).ConfigureAwait(false);
				if (_stockSourceField is not null)
				{
					stockFieldOverrides[itemId] = value;
				}
			}

			return (IReadOnlyCollection<Item>)[.. entities.Select(entity => ToDomainWithInventory(entity, inventoryByItemRef, selectedStockRef, stockFieldOverrides, _stockSourceField is not null))];
		}, "SepidarDbItemRepository.FindByCode", cancellationToken);
	}

	public Task<IReadOnlyCollection<Item>> GetAllLiveAsync(CancellationToken cancellationToken)
		=> GetAllAsync(stockId: null, applyCurrentFiscalYear: false, cancellationToken);

	public async Task<PagedResult<Item>> GetPagedAsync(
		ItemFilter filter,
		ItemSort sort,
		int pageNumber,
		int pageSize,
		CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var query = _context.Items
				.Include(i => i.PrimaryUnit)
				.Include(i => i.SecondaryUnit)
				.Include(i => i.SaleGroup)
				.Include(i => i.CodingGroup)
				.Include(i => i.PurchaseGroup)
				.AsQueryable();

			// Apply filters
			if (!string.IsNullOrWhiteSpace(filter.Title))
			{
				query = query.Where(i => i.Title.Contains(filter.Title));
			}

			if (!string.IsNullOrWhiteSpace(filter.Code))
			{
				query = query.Where(i => i.Code.Contains(filter.Code));
			}

			if (!string.IsNullOrWhiteSpace(filter.Barcode))
			{
				query = query.Where(i => i.BarCode != null && i.BarCode.Contains(filter.Barcode));
			}

			if (filter.IsActive.HasValue)
			{
				query = query.Where(i => i.IsActive == filter.IsActive.Value);
			}

			if (filter.IsSellable.HasValue)
			{
				query = query.Where(i => i.Sellable == filter.IsSellable.Value);
			}

			// Apply sorting
			query = ApplySorting(query, sort);

			var totalCount = await query.CountAsync(token);

			var entities = await query
				.Skip((pageNumber - 1) * pageSize)
				.Take(pageSize)
				.ToListAsync(token);

			var inventoryByItemRef = await LoadInventoryByItemAndStockAsync(token);
			var stockFieldOverrides = await LoadStockFieldOverridesAsync(token).ConfigureAwait(false);
			var items = entities
				.Select(entity => ToDomainWithInventory(entity, inventoryByItemRef, selectedStockRef: null, stockFieldOverrides, _stockSourceField is not null))
				.ToArray();

			return new PagedResult<Item>(items, pageNumber, pageSize, totalCount);
		}, "SepidarDbItemRepository.GetPaged", cancellationToken);
	}

	public async Task<Item?> GetByIdAsync(string id, string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Item, id);
			if (providerId is null)
			{
				return null;
			}

			var entity = await _context.Items
				.Include(i => i.PrimaryUnit)
				.Include(i => i.SecondaryUnit)
				.Include(i => i.SaleGroup)
				.Include(i => i.CodingGroup)
				.Include(i => i.PurchaseGroup)
				.Where(i => i.ItemId == providerId.Value)
				.FirstOrDefaultAsync(token);

			if (entity is null)
			{
				return null;
			}

			var selectedStockRef = TryResolveProviderStockId(stockId);
			var currentFiscalYear = applyCurrentFiscalYear
				? await _fiscalYearResolver.ResolveAsync(token).ConfigureAwait(false)
				: null;
			var inventoryByItemRef = currentFiscalYear is null
				? await LoadInventoryByItemAndStockAsync(entity.ItemId, token).ConfigureAwait(false)
				: await LoadInventoryByItemAndStockAsync(entity.ItemId, currentFiscalYear.FiscalYearId, token).ConfigureAwait(false);
			var stockFieldOverride = await LoadStockFieldOverrideAsync(entity.ItemId, token).ConfigureAwait(false);
			return ToDomainWithInventory(entity, inventoryByItemRef, selectedStockRef, ToOverrideMap(entity.ItemId, stockFieldOverride), _stockSourceField is not null);
		}, "SepidarDbItemRepository.GetById", cancellationToken);
	}

	public async Task<Item?> GetByCodeAsync(string code, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			if (string.IsNullOrWhiteSpace(code))
			{
				return null;
			}

			var trimmedCode = code.Trim();

			var entity = await _context.Items
				.Include(i => i.PrimaryUnit)
				.Include(i => i.SecondaryUnit)
				.Include(i => i.SaleGroup)
				.Include(i => i.CodingGroup)
				.Include(i => i.PurchaseGroup)
				.Where(i => i.Code != null && i.Code.Trim() == trimmedCode && i.IsActive)
				.FirstOrDefaultAsync(token);

			if (entity is null)
			{
				return null;
			}

			var stockFieldOverride = await LoadStockFieldOverrideAsync(entity.ItemId, token).ConfigureAwait(false);
			return ToDomainWithInventory(entity, await LoadInventoryByItemAndStockAsync(entity.ItemId, token), selectedStockRef: null, ToOverrideMap(entity.ItemId, stockFieldOverride), _stockSourceField is not null);
		}, "SepidarDbItemRepository.GetByCode", cancellationToken);
	}

	public Task<Item> CreateAsync(Item item, CancellationToken cancellationToken)
		=> CreateInternalAsync(item, cancellationToken);

	public Task<Item> UpdateAsync(string id, Item item, CancellationToken cancellationToken)
		=> UpdateInternalAsync(id, item, cancellationToken);

	public Task DeleteAsync(string id, CancellationToken cancellationToken)
		=> DeleteInternalAsync(id, cancellationToken);

	private async Task<Item> CreateInternalAsync(Item item, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var entity = new Models.ItemEntity();
			ApplyItemValues(entity, item);

			_context.Items.Add(entity);
			await _context.SaveChangesAsync(token);

			var stockFieldOverride = await LoadStockFieldOverrideAsync(entity.ItemId, token).ConfigureAwait(false);
			return ToDomainWithInventory(
				entity,
				await LoadInventoryByItemAndStockAsync(entity.ItemId, token),
				selectedStockRef: null,
				ToOverrideMap(entity.ItemId, stockFieldOverride),
				_stockSourceField is not null);
		}, "SepidarDbItemRepository.Create", cancellationToken);
	}

	private async Task<Item> UpdateInternalAsync(string id, Item item, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Item, id);
			if (providerId is null)
			{
				throw new NotFoundException("Item", id);
			}

			var entity = await _context.Items
				.Where(i => i.ItemId == providerId.Value)
				.FirstOrDefaultAsync(token);

			if (entity is null)
			{
				throw new NotFoundException("Item", id);
			}

			ApplyItemValues(entity, item);
			await _context.SaveChangesAsync(token);

			var stockFieldOverride = await LoadStockFieldOverrideAsync(entity.ItemId, token).ConfigureAwait(false);
			return ToDomainWithInventory(
				entity,
				await LoadInventoryByItemAndStockAsync(entity.ItemId, token),
				selectedStockRef: null,
				ToOverrideMap(entity.ItemId, stockFieldOverride),
				_stockSourceField is not null);
		}, "SepidarDbItemRepository.Update", cancellationToken);
	}

	private async Task DeleteInternalAsync(string id, CancellationToken cancellationToken)
	{
		await _retryPolicy.ExecuteAsync(async token =>
		{
			var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Item, id);
			if (providerId is null)
			{
				throw new NotFoundException("Item", id);
			}

			var entity = await _context.Items
				.Where(i => i.ItemId == providerId.Value)
				.FirstOrDefaultAsync(token);

			if (entity is null)
			{
				throw new NotFoundException("Item", id);
			}

			_context.Items.Remove(entity);
			await _context.SaveChangesAsync(token);
		}, "SepidarDbItemRepository.Delete", cancellationToken);
	}

	private static void ApplyItemValues(Models.ItemEntity entity, Item item)
	{
		entity.Code = item.Code;
		entity.Title = item.Title;
		entity.BarCode = item.Barcode;
		entity.IsActive = item.IsActive;
		entity.Sellable = item.IsSellable;
		entity.Type = MapItemType(item.Type);
		entity.UnitRef = TryResolveProviderEntityId(item.PrimaryUnitId, SepidarEntityNames.Unit);
		entity.SecondaryUnitRef = TryResolveProviderEntityId(item.SecondaryUnitId, SepidarEntityNames.Unit);
		entity.UnitsRatio = item.UnitsRatio.HasValue ? (double?)item.UnitsRatio.Value : null;
		entity.IsUnitRatioConstant = item.IsUnitRatioConstant;
		entity.Weight = item.Weight;
		entity.Volume = item.Volume;
		entity.TaxExempt = item.IsTaxExempt;
		entity.TaxRate = item.TaxRate ?? decimal.Zero;
		entity.DutyRate = item.DutyRate ?? decimal.Zero;
		entity.SaleGroupRef = TryResolveProviderEntityId(item.SaleGroupId, SepidarEntityNames.Category);
		entity.CodingGroupRef = TryResolveProviderEntityId(item.CodingGroupId, SepidarEntityNames.Category);
		entity.PurchaseGroupRef = TryResolveProviderEntityId(item.PurchaseGroupId, SepidarEntityNames.Category);
	}

	private async Task<Dictionary<int, IReadOnlyCollection<(int StockRef, decimal Quantity)>>> LoadInventoryByItemAndStockAsync(
		CancellationToken cancellationToken)
	{
		var rows = await _context.ItemStockSummaries
			.AsNoTracking()
			.GroupBy(summary => new { summary.ItemRef, summary.StockRef })
			.Select(group => new
			{
				group.Key.ItemRef,
				group.Key.StockRef,
				Quantity = group.Sum(summary => summary.Quantity)
			})
			.ToListAsync(cancellationToken);

		return rows
			.GroupBy(x => x.ItemRef)
			.ToDictionary(
				group => group.Key,
				group => (IReadOnlyCollection<(int StockRef, decimal Quantity)>)group
					.Select(x => (x.StockRef, x.Quantity))
					.ToArray());
	}

	private async Task<Dictionary<int, IReadOnlyCollection<(int StockRef, decimal Quantity)>>> LoadInventoryByItemAndStockAsync(
		int itemId,
		CancellationToken cancellationToken)
	{
		var rows = await _context.ItemStockSummaries
			.AsNoTracking()
			.Where(summary => summary.ItemRef == itemId)
			.GroupBy(summary => new { summary.ItemRef, summary.StockRef })
			.Select(group => new
			{
				group.Key.ItemRef,
				group.Key.StockRef,
				Quantity = group.Sum(summary => summary.Quantity)
			})
			.ToListAsync(cancellationToken);

		return rows
			.GroupBy(x => x.ItemRef)
			.ToDictionary(
				group => group.Key,
				group =>
				(IReadOnlyCollection<(int StockRef, decimal Quantity)>)group
					.Select(x => (x.StockRef, x.Quantity))
					.ToArray());
	}

	private async Task<Dictionary<int, IReadOnlyCollection<(int StockRef, decimal Quantity)>>> LoadInventoryByFiscalYearAsync(
		int fiscalYearId,
		CancellationToken cancellationToken)
	{
		var receiptRows = _context.InventoryReceiptItems
			.AsNoTracking()
			.Where(item => item.InventoryReceipt != null && item.InventoryReceipt.FiscalYearRef == fiscalYearId)
			.Select(item => new
			{
				item.ItemRef,
				item.InventoryReceipt!.StockRef,
				Quantity = item.IsReturn || item.InventoryReceipt.IsReturn ? -item.Quantity : item.Quantity
			});

		var deliveryRows = _context.InventoryDeliveryItems
			.AsNoTracking()
			.Where(item => item.InventoryDelivery != null && item.InventoryDelivery.FiscalYearRef == fiscalYearId)
			.Select(item => new
			{
				item.ItemRef,
				item.InventoryDelivery!.StockRef,
				Quantity = item.IsReturn || item.InventoryDelivery.IsReturn ? item.Quantity : -item.Quantity
			});

		var rows = await receiptRows
			.Concat(deliveryRows)
			.GroupBy(row => new { row.ItemRef, row.StockRef })
			.Select(group => new
			{
				group.Key.ItemRef,
				group.Key.StockRef,
				Quantity = group.Sum(row => row.Quantity)
			})
			.ToListAsync(cancellationToken)
			.ConfigureAwait(false);

		return ToInventoryDictionary(rows.Select(row => (row.ItemRef, row.StockRef, row.Quantity)));
	}

	private async Task<Dictionary<int, IReadOnlyCollection<(int StockRef, decimal Quantity)>>> LoadInventoryByItemAndStockAsync(
		int itemId,
		int fiscalYearId,
		CancellationToken cancellationToken)
	{
		var receiptRows = _context.InventoryReceiptItems
			.AsNoTracking()
			.Where(item => item.ItemRef == itemId && item.InventoryReceipt != null && item.InventoryReceipt.FiscalYearRef == fiscalYearId)
			.Select(item => new
			{
				item.ItemRef,
				item.InventoryReceipt!.StockRef,
				Quantity = item.IsReturn || item.InventoryReceipt.IsReturn ? -item.Quantity : item.Quantity
			});

		var deliveryRows = _context.InventoryDeliveryItems
			.AsNoTracking()
			.Where(item => item.ItemRef == itemId && item.InventoryDelivery != null && item.InventoryDelivery.FiscalYearRef == fiscalYearId)
			.Select(item => new
			{
				item.ItemRef,
				item.InventoryDelivery!.StockRef,
				Quantity = item.IsReturn || item.InventoryDelivery.IsReturn ? item.Quantity : -item.Quantity
			});

		var rows = await receiptRows
			.Concat(deliveryRows)
			.GroupBy(row => new { row.ItemRef, row.StockRef })
			.Select(group => new
			{
				group.Key.ItemRef,
				group.Key.StockRef,
				Quantity = group.Sum(row => row.Quantity)
			})
			.ToListAsync(cancellationToken)
			.ConfigureAwait(false);

		return ToInventoryDictionary(rows.Select(row => (row.ItemRef, row.StockRef, row.Quantity)));
	}

	private static Dictionary<int, IReadOnlyCollection<(int StockRef, decimal Quantity)>> ToInventoryDictionary(
		IEnumerable<(int ItemRef, int StockRef, decimal Quantity)> rows)
	{
		return rows
			.GroupBy(x => x.ItemRef)
			.ToDictionary(
				group => group.Key,
				group => (IReadOnlyCollection<(int StockRef, decimal Quantity)>)group
					.Select(x => (x.StockRef, x.Quantity))
					.ToArray());
	}

	private static Item ToDomainWithInventory(
		Models.ItemEntity entity,
		IReadOnlyDictionary<int, IReadOnlyCollection<(int StockRef, decimal Quantity)>> inventoryByItemRef,
		int? selectedStockRef,
		IReadOnlyDictionary<int, decimal?>? stockFieldOverrides,
		bool stockSourceConfigured)
	{
		var domainItem = ItemMapper.ToDomain(entity);

		// A valid configured value is authoritative, including an explicit zero.
		// A missing/blank/non-numeric value is not zero: retain the ledger quantity
		// for general Catalog consumers, but mark it unavailable so Woo sync leaves
		// that product's current price and stock untouched.
		if (stockSourceConfigured
			&& stockFieldOverrides is not null
			&& stockFieldOverrides.TryGetValue(entity.ItemId, out var overrideQuantity)
			&& overrideQuantity.HasValue)
		{
			return domainItem with { TotalInventory = overrideQuantity.Value, HasStockSourceValue = true };
		}

		inventoryByItemRef.TryGetValue(entity.ItemId, out var stockRows);

		var totalInventory = decimal.Zero;
		if (stockRows is not null && stockRows.Count > 0)
		{
			totalInventory = selectedStockRef.HasValue
				? stockRows
					.Where(row => row.StockRef == selectedStockRef.Value)
					.Sum(row => row.Quantity)
				: stockRows.Sum(row => row.Quantity);
		}

		return domainItem with
		{
			TotalInventory = totalInventory,
			HasStockSourceValue = !stockSourceConfigured
		};
	}

	private sealed class StockFieldRow
	{
		public int ItemId { get; set; }
		public decimal? Value { get; set; }
	}

	/// <summary>
	/// Loads every item's configured stock-source value. Null values are retained in the
	/// dictionary so callers can distinguish an explicit numeric zero from a missing or
	/// non-numeric source value.
	/// </summary>
	private async Task<IReadOnlyDictionary<int, decimal?>> LoadStockFieldOverridesAsync(CancellationToken cancellationToken)
	{
		if (_stockSourceField is null)
		{
			return EmptyStockFieldOverrides;
		}

		// Table and column names are quoted after strict identifier validation; values
		// remain database data and are converted with TRY_CONVERT so blank/bad text
		// becomes unavailable rather than being mistaken for an authoritative zero.
#pragma warning disable EF1002 // identifiers are allow-listed and quoted before interpolation.
		var rows = await _context.Database
			.SqlQueryRaw<StockFieldRow>(BuildStockSourceQuery())
			.ToListAsync(cancellationToken)
			.ConfigureAwait(false);
#pragma warning restore EF1002

		return rows.ToDictionary(row => row.ItemId, row => row.Value);
	}

	private async Task<decimal?> LoadStockFieldOverrideAsync(int itemId, CancellationToken cancellationToken)
	{
		if (_stockSourceField is null)
		{
			return null;
		}

#pragma warning disable EF1002 // _stockSourceField is an identifier (allow-listed); itemId is the only real parameter, bound via {0}.
		var row = await _context.Database
			.SqlQueryRaw<StockFieldRow>(
				$"{BuildStockSourceQuery()} WHERE {_stockSourceItemIdColumn} = {{0}}",
				itemId)
			.ToListAsync(cancellationToken)
			.ConfigureAwait(false);
#pragma warning restore EF1002

		return row.Count > 0 ? row[0].Value : null;
	}

	private string BuildStockSourceQuery() =>
		$"SELECT {_stockSourceItemIdColumn} AS ItemId, " +
		$"TRY_CONVERT(decimal(28,6), NULLIF(LTRIM(RTRIM(CONVERT(nvarchar(4000), [{_stockSourceField}]))), N'')) AS Value " +
		$"FROM {_stockSourceTable}";

	private static readonly IReadOnlyDictionary<int, decimal?> EmptyStockFieldOverrides =
		new Dictionary<int, decimal?>();

	private IReadOnlyDictionary<int, decimal?> ToOverrideMap(int itemId, decimal? value)
		=> _stockSourceField is not null
			? new Dictionary<int, decimal?> { [itemId] = value }
			: EmptyStockFieldOverrides;

	private static int? TryResolveProviderStockId(string? stockId)
	{
		if (string.IsNullOrWhiteSpace(stockId))
		{
			return null;
		}

		var trimmed = stockId.Trim();
		if (int.TryParse(trimmed, out var numericStockId))
		{
			return numericStockId;
		}

		var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Stock, trimmed);
		return providerId;
	}

	private static int? TryResolveProviderEntityId(string? id, string entityName)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return null;
		}

		return BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, entityName, id.Trim());
	}

	private static int MapItemType(ItemType type)
	{
		return type switch
		{
			ItemType.Goods => 1,
			ItemType.Service => 2,
			ItemType.Asset => 3,
			_ => 1
		};
	}

	private static IQueryable<Models.ItemEntity> ApplySorting(IQueryable<Models.ItemEntity> query, ItemSort sort)
	{
		return sort.Field switch
		{
			ItemSortField.Title => sort.Direction == SortDirection.Asc
				? query.OrderBy(i => i.Title)
				: query.OrderByDescending(i => i.Title),
			ItemSortField.Code => sort.Direction == SortDirection.Asc
				? query.OrderBy(i => i.Code)
				: query.OrderByDescending(i => i.Code),
			ItemSortField.Barcode => sort.Direction == SortDirection.Asc
				? query.OrderBy(i => i.BarCode)
				: query.OrderByDescending(i => i.BarCode),
			_ => query.OrderBy(i => i.ItemId)
		};
	}
}
