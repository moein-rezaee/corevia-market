using CatalogService.Application.Common.Configuration;
using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Products;
using Microsoft.Extensions.Options;
using Xunit;

namespace CatalogService.Application.Tests;

public sealed class DirectProductRepositoryCodeLookupTests
{
	private static readonly ProductSort Sort = new(ProductSortField.Title, SortDirection.Asc);

	private static ProductFilter ByCode(string code) => new(null, null, code, null, null, false, null);

	private static Item I(string code) => new() { Id = "I" + code, Code = code, Title = "t" + code, IsActive = true };

	private static Price Pr(string code, decimal fee) => new() { Id = "P" + code, ItemId = "I" + code, Fee = fee };

	[Fact]
	public async Task A_code_lookup_reads_only_the_matching_item_and_its_prices()
	{
		var items = new FakeItems([I("10100007"), I("17100043"), I("23400019")], supportsTargetedLookup: true);
		var prices = new FakePrices([Pr("10100007", 1), Pr("17100043", 7), Pr("23400019", 3)], supportsTargetedLookup: true);
		var repository = Create(items, prices);

		var page = await repository.GetPagedAsync(ByCode("17100043"), Sort, 1, 50, CancellationToken.None);

		Assert.Equal(1, page.TotalCount);
		Assert.Equal(7m, page.Items.Single().MaxPrice);
		Assert.Equal(0, items.FullReads);
		Assert.Equal(0, prices.FullReads);
	}

	[Fact]
	public async Task A_provider_without_a_targeted_lookup_still_returns_the_correct_product()
	{
		var items = new FakeItems([I("10100007"), I("17100043")], supportsTargetedLookup: false);
		var prices = new FakePrices([Pr("17100043", 7)], supportsTargetedLookup: false);
		var repository = Create(items, prices);

		var page = await repository.GetPagedAsync(ByCode("17100043"), Sort, 1, 50, CancellationToken.None);

		Assert.Equal(1, page.TotalCount);
		Assert.Equal("17100043", page.Items.Single().Code);
		Assert.Equal(1, items.FullReads);
	}

	[Fact]
	public async Task A_targeted_lookup_that_finds_nothing_falls_back_to_the_full_normalised_search()
	{
		var items = new FakeItems([I("17100043")], supportsTargetedLookup: true, targetedReturnsNothing: true);
		var prices = new FakePrices([Pr("17100043", 7)], supportsTargetedLookup: true);
		var repository = Create(items, prices);

		var page = await repository.GetPagedAsync(ByCode("17100043"), Sort, 1, 50, CancellationToken.None);

		Assert.Equal(1, page.TotalCount);
		Assert.Equal(1, items.FullReads);
	}

	private static DirectProductRepository Create(FakeItems items, FakePrices prices) =>
		new(items, prices, new FakeUnits(), new FakeSaleTypes(), Options.Create(new ProductVisibilityOptions()));

	private sealed class FakeItems(IReadOnlyCollection<Item> all, bool supportsTargetedLookup, bool targetedReturnsNothing = false) : IItemRepository
	{
		public int FullReads { get; private set; }

		public Task<IReadOnlyCollection<Item>> GetAllAsync(string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken)
		{
			FullReads++;
			return Task.FromResult(all);
		}

		public Task<IReadOnlyCollection<Item>?> FindByCodeAsync(string code, string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken)
		{
			if (!supportsTargetedLookup)
			{
				return Task.FromResult<IReadOnlyCollection<Item>?>(null);
			}

			IReadOnlyCollection<Item> found = targetedReturnsNothing ? [] : [.. all.Where(item => item.Code.Contains(code))];
			return Task.FromResult<IReadOnlyCollection<Item>?>(found);
		}

		public Task<IReadOnlyCollection<Item>> GetAllLiveAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
		public Task<PagedResult<Item>> GetPagedAsync(ItemFilter filter, ItemSort sort, int pageNumber, int pageSize, CancellationToken cancellationToken) => throw new NotSupportedException();
		public Task<Item?> GetByIdAsync(string id, string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken) => throw new NotSupportedException();
	}

	private sealed class FakePrices(IReadOnlyCollection<Price> all, bool supportsTargetedLookup) : IPriceRepository
	{
		public int FullReads { get; private set; }

		public Task<IReadOnlyCollection<Price>> GetAllAsync(bool applyCurrentFiscalYear, CancellationToken cancellationToken)
		{
			FullReads++;
			return Task.FromResult(all);
		}

		public Task<IReadOnlyCollection<Price>?> GetForItemsAsync(IReadOnlyCollection<string> itemIds, bool applyCurrentFiscalYear, CancellationToken cancellationToken)
			=> Task.FromResult<IReadOnlyCollection<Price>?>(supportsTargetedLookup ? [.. all.Where(price => itemIds.Contains(price.ItemId))] : null);

		public Task<IReadOnlyCollection<Price>> GetAllLiveAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
		public Task<PagedResult<Price>> GetPagedAsync(PriceFilter filter, PriceSort sort, int pageNumber, int pageSize, CancellationToken cancellationToken) => throw new NotSupportedException();
		public Task<Price?> GetByIdAsync(string id, CancellationToken cancellationToken) => throw new NotSupportedException();
	}

	private sealed class FakeUnits : IUnitRepository
	{
		public Task<IReadOnlyCollection<Unit>> GetAllAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyCollection<Unit>>([]);
		public Task<PagedResult<Unit>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken) => throw new NotSupportedException();
		public Task<Unit?> GetByIdAsync(string id, CancellationToken cancellationToken) => throw new NotSupportedException();
		public Task<Unit> CreateAsync(Unit unit, CancellationToken cancellationToken) => throw new NotSupportedException();
		public Task<Unit> UpdateAsync(string id, Unit unit, CancellationToken cancellationToken) => throw new NotSupportedException();
		public Task DeleteAsync(string id, CancellationToken cancellationToken) => throw new NotSupportedException();
	}

	private sealed class FakeSaleTypes : ISaleTypeRepository
	{
		public Task<IReadOnlyCollection<SaleType>> GetAllAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyCollection<SaleType>>([]);
		public Task<PagedResult<SaleType>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken) => throw new NotSupportedException();
		public Task<SaleType?> GetByIdAsync(string id, CancellationToken cancellationToken) => throw new NotSupportedException();
		public Task<SaleType> CreateAsync(SaleType saleType, CancellationToken cancellationToken) => throw new NotSupportedException();
		public Task<SaleType> UpdateAsync(string id, SaleType saleType, CancellationToken cancellationToken) => throw new NotSupportedException();
		public Task DeleteAsync(string id, CancellationToken cancellationToken) => throw new NotSupportedException();
	}
}
