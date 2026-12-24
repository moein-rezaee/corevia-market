using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CatalogService.Application.Features.Stocks.Dtos;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Stocks.Queries.CheckAvailabilityBatch;

public sealed class CheckAvailabilityBatchQueryHandler : IRequestHandler<CheckAvailabilityBatchQuery, IReadOnlyCollection<StockAvailabilityDto>>
{
    private readonly IItemRepository _itemRepository;

    public CheckAvailabilityBatchQueryHandler(IItemRepository itemRepository)
    {
        _itemRepository = itemRepository;
    }

    public async Task<IReadOnlyCollection<StockAvailabilityDto>> Handle(CheckAvailabilityBatchQuery request, CancellationToken cancellationToken)
    {
        var results = new List<StockAvailabilityDto>(request.Items.Count);

        foreach (var item in request.Items)
        {
            if (string.IsNullOrWhiteSpace(item.ItemId))
            {
                results.Add(new StockAvailabilityDto(item.ItemId, item.UnitId, item.Quantity, false, null));
                continue;
            }

            var catalogItem = await _itemRepository
                .GetByIdAsync(item.ItemId, stockId: null, applyCurrentFiscalYear: false, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            if (catalogItem is null || !catalogItem.IsActive || !catalogItem.IsSellable)
            {
                results.Add(new StockAvailabilityDto(item.ItemId, item.UnitId, item.Quantity, false, null));
                continue;
            }

            decimal availableQuantity;

            if (string.IsNullOrWhiteSpace(item.UnitId) || catalogItem.PrimaryUnitId is null)
            {
                availableQuantity = catalogItem.TotalInventory;
            }
            else if (string.Equals(item.UnitId, catalogItem.PrimaryUnitId, StringComparison.OrdinalIgnoreCase))
            {
                availableQuantity = catalogItem.TotalInventory;
            }
            else if (catalogItem.SecondaryUnitId is not null &&
                     string.Equals(item.UnitId, catalogItem.SecondaryUnitId, StringComparison.OrdinalIgnoreCase) &&
                     catalogItem.UnitsRatio.HasValue &&
                     catalogItem.UnitsRatio.Value > 0)
            {
                availableQuantity = catalogItem.TotalInventory * catalogItem.UnitsRatio.Value;
            }
            else
            {
                results.Add(new StockAvailabilityDto(item.ItemId, item.UnitId, item.Quantity, false, null));
                continue;
            }

            var isAvailable = availableQuantity >= item.Quantity;

            results.Add(new StockAvailabilityDto(
                item.ItemId,
                item.UnitId,
                item.Quantity,
                isAvailable,
                availableQuantity));
        }

        return results;
    }
}
