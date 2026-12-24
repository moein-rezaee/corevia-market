using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Common.Sorting;
using CatalogService.Application.Features.Prices.Dtos;
using CatalogService.Application.Features.Prices.Mappers;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using MediatR;
using AppSortDirection = CatalogService.Application.Common.Sorting.SortDirection;
using DomainSortDirection = CatalogService.Domain.Common.SortDirection;

namespace CatalogService.Application.Features.Prices.Queries.GetPaged;

public sealed class GetPricesPagedQueryHandler : IRequestHandler<GetPricesPagedQuery, PagedResponse<PriceDto>>
{
    private readonly IPriceRepository _repository;
    private readonly ISaleTypeRepository _saleTypeRepository;
    private readonly IItemRepository _itemRepository;
    private readonly ICurrencyRepository _currencyRepository;
    private readonly IUnitRepository _unitRepository;

    public GetPricesPagedQueryHandler(
        IPriceRepository repository,
        ISaleTypeRepository saleTypeRepository,
        IItemRepository itemRepository,
        ICurrencyRepository currencyRepository,
        IUnitRepository unitRepository)
    {
        _repository = repository;
        _saleTypeRepository = saleTypeRepository;
        _itemRepository = itemRepository;
        _currencyRepository = currencyRepository;
        _unitRepository = unitRepository;
    }

    public async Task<PagedResponse<PriceDto>> Handle(GetPricesPagedQuery request, CancellationToken cancellationToken)
    {
        var filter = new PriceFilter(request.SaleTypeId, request.ItemId);
        var sortDir = request.SortDirection == AppSortDirection.Desc ? DomainSortDirection.Desc : DomainSortDirection.Asc;
        var sort = new PriceSort(request.SortBy, sortDir);

        var result = await _repository.GetPagedAsync(filter, sort, request.PageNumber, request.PageSize, cancellationToken).ConfigureAwait(false);

        var saleTypes = (await _saleTypeRepository.GetAllAsync(cancellationToken).ConfigureAwait(false)).ToDictionary(x => x.Id, x => x);
        var items = (await _itemRepository.GetAllAsync(stockId: null, applyCurrentFiscalYear: false, cancellationToken: cancellationToken).ConfigureAwait(false)).ToDictionary(x => x.Id, x => x);
        var currencies = (await _currencyRepository.GetAllAsync(cancellationToken).ConfigureAwait(false)).ToDictionary(x => x.Id, x => x);
        var units = (await _unitRepository.GetAllAsync(cancellationToken).ConfigureAwait(false)).ToDictionary(x => x.Id, x => x);

        var dtos = result.Items.Select(x => PriceMapper.ToDto(x, saleTypes, items, currencies, units)).ToArray();
        return new PagedResponse<PriceDto>(dtos, result.PageNumber, result.PageSize, result.TotalCount);
    }
}
