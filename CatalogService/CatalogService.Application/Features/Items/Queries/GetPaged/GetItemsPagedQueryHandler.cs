using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Features.Items.Dtos;
using CatalogService.Application.Features.Items.Mappers;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using MediatR;
using AppSortDirection = CatalogService.Application.Common.Sorting.SortDirection;
using DomainSortDirection = CatalogService.Domain.Common.SortDirection;

namespace CatalogService.Application.Features.Items.Queries.GetPaged;

public sealed class GetItemsPagedQueryHandler : IRequestHandler<GetItemsPagedQuery, PagedResponse<ItemDto>>
{
    private readonly IItemRepository _repository;
    private readonly IUnitRepository _unitRepository;

    public GetItemsPagedQueryHandler(IItemRepository repository, IUnitRepository unitRepository)
    {
        _repository = repository;
        _unitRepository = unitRepository;
    }

    public async Task<PagedResponse<ItemDto>> Handle(GetItemsPagedQuery request, CancellationToken cancellationToken)
    {
        var filter = new ItemFilter(request.Title, request.Code, request.Barcode, request.IsActive, request.IsSellable);
        var sortDirection = request.SortDirection == AppSortDirection.Desc
            ? DomainSortDirection.Desc
            : DomainSortDirection.Asc;
        var sort = new ItemSort(request.SortBy, sortDirection);

        var result = await _repository.GetPagedAsync(filter, sort, request.PageNumber, request.PageSize, cancellationToken).ConfigureAwait(false);
        var units = await _unitRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var unitsById = units.ToDictionary(u => u.Id, u => u);
        var items = result.Items.Select(x => ItemMapper.ToDto(x, unitsById)).ToArray();
        return new PagedResponse<ItemDto>(items, result.PageNumber, result.PageSize, result.TotalCount);
    }
}
