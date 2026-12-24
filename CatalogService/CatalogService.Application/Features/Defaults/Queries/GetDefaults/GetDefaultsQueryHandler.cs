using CatalogService.Application.Features.Defaults.Dtos;
using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Defaults.Queries.GetDefaults;

/// <summary>
/// Handler for GetDefaultsQuery.
/// Returns the default Currency (IsMain=true), Stock (first active), and SaleType (first available).
/// </summary>
public sealed class GetDefaultsQueryHandler : IRequestHandler<GetDefaultsQuery, DefaultsDto>
{
	private readonly ICurrencyRepository _currencyRepository;
	private readonly IStockRepository _stockRepository;
	private readonly ISaleTypeRepository _saleTypeRepository;
	private readonly IItemRepository _itemRepository;

	public GetDefaultsQueryHandler(
	    ICurrencyRepository currencyRepository,
	    IStockRepository stockRepository,
	    ISaleTypeRepository saleTypeRepository,
	    IItemRepository itemRepository)
	{
		_currencyRepository = currencyRepository;
		_stockRepository = stockRepository;
		_saleTypeRepository = saleTypeRepository;
		_itemRepository = itemRepository;
	}

	public async Task<DefaultsDto> Handle(GetDefaultsQuery request, CancellationToken cancellationToken)
	{
		// Get default currency (IsMain = true)
		var currencies = await _currencyRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
		var defaultCurrency = currencies.FirstOrDefault(c => c.IsMain);

		// Get default stock (first active)
		var stocks = await _stockRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
		var defaultStock = stocks.FirstOrDefault(s => s.IsActive);

		// Get default sale type (first available)
		var saleTypes = await _saleTypeRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
		var defaultSaleType = saleTypes.FirstOrDefault(st => st.IsAvailable);

		var sellableItems = await _itemRepository
			.GetPagedAsync(
				new ItemFilter(Title: null, Code: null, Barcode: null, IsActive: true, IsSellable: true),
				new ItemSort(ItemSortField.Title, SortDirection.Asc),
				pageNumber: 1,
				pageSize: 50,
				cancellationToken)
			.ConfigureAwait(false);
		var walletTopUpItem =
			sellableItems.Items.FirstOrDefault(i => i.Type == ItemType.Service) ??
			sellableItems.Items.FirstOrDefault();

		return new DefaultsDto(
		    DefaultCurrencyId: defaultCurrency?.Id,
		    DefaultStockId: defaultStock?.Id,
		    DefaultSaleTypeId: defaultSaleType?.Id,
		    DefaultWalletTopUpItemId: walletTopUpItem?.Id
		);
	}
}
