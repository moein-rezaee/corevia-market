using System;
using System.Linq;
using CatalogService.Application.Features.Items.Dtos;
using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Items.Queries.ValidateItems;

/// <summary>
/// Handler for ValidateItemsQuery.
/// Validates multiple item IDs and returns their existence status.
/// </summary>
public sealed class ValidateItemsQueryHandler : IRequestHandler<ValidateItemsQuery, IReadOnlyCollection<ItemValidationDto>>
{
	private readonly IItemRepository _itemRepository;

	public ValidateItemsQueryHandler(IItemRepository itemRepository)
	{
		_itemRepository = itemRepository;
	}

	public async Task<IReadOnlyCollection<ItemValidationDto>> Handle(ValidateItemsQuery request, CancellationToken cancellationToken)
	{
		var results = new List<ItemValidationDto>();

		foreach (var itemId in request.ItemIds)
		{
			Item? item = null;
			var searchTerm = itemId?.Trim();

			if (string.IsNullOrWhiteSpace(searchTerm))
			{
				results.Add(new ItemValidationDto(ItemId: itemId, Exists: false, Title: null));
				continue;
			}

			// 1. سعی کن با Business ID پیدا کنی
			item = await _itemRepository.GetByIdAsync(searchTerm, stockId: null, applyCurrentFiscalYear: false, cancellationToken: cancellationToken).ConfigureAwait(false);

			//TODO: resolve for find item

			// 5. اگر هنوز پیدا نشد، با Title جستجو کن (برای نام محصولات WooCommerce)
			if (item is null)
			{
				var titleFilter = new ItemFilter(searchTerm, null, null, true, true);
				var titleResult = await _itemRepository.GetPagedAsync(titleFilter, new ItemSort(ItemSortField.Title, SortDirection.Asc), 1, 5, cancellationToken).ConfigureAwait(false);
				item = titleResult.Items.FirstOrDefault();
			}

			results.Add(new ItemValidationDto(
			    ItemId: itemId,
			    Exists: item is not null,
			    Title: item?.Title
			));
		}

		return results;
	}
}
