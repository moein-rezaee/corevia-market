using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CatalogService.Application.Features.Prices.Dtos;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Prices.Queries.ResolvePriceBatch;

public sealed class ResolvePriceBatchQueryHandler : IRequestHandler<ResolvePriceBatchQuery, IReadOnlyCollection<ResolvedPriceDto>>
{
    private readonly IPriceRepository _priceRepository;

    public ResolvePriceBatchQueryHandler(IPriceRepository priceRepository)
    {
        _priceRepository = priceRepository;
    }

    public async Task<IReadOnlyCollection<ResolvedPriceDto>> Handle(ResolvePriceBatchQuery request, CancellationToken cancellationToken)
    {
        var results = new List<ResolvedPriceDto>(request.Items.Count);

        foreach (var item in request.Items)
        {
            var filter = new PriceFilter(item.SaleTypeId, item.ItemId);
            var sort = new PriceSort(PriceSortField.Fee, Domain.Common.SortDirection.Desc);

            var paged = await _priceRepository.GetPagedAsync(filter, sort, 1, 1000, cancellationToken).ConfigureAwait(false);
            var price = paged.Items.FirstOrDefault(p => string.IsNullOrWhiteSpace(item.UnitId) || p.UnitId == item.UnitId);

            if (price is null)
            {
                results.Add(new ResolvedPriceDto(item.SaleTypeId, item.ItemId, item.UnitId, null, null, false));
            }
            else
            {
                results.Add(new ResolvedPriceDto(
                    price.SaleTypeId,
                    price.ItemId,
                    price.UnitId,
                    price.CurrencyId,
                    price.Fee,
                    true));
            }
        }

        return results;
    }
}
