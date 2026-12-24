using System.Linq;
using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Features.Units.Dtos;
using CatalogService.Application.Features.Units.Mappers;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Units.Queries.GetPaged;

public sealed class GetUnitsPagedQueryHandler : IRequestHandler<GetUnitsPagedQuery, PagedResponse<UnitDto>>
{
    private readonly IUnitRepository _repository;

    public GetUnitsPagedQueryHandler(IUnitRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResponse<UnitDto>> Handle(GetUnitsPagedQuery request, CancellationToken cancellationToken)
    {
        var result = await _repository.GetPagedAsync(request.PageNumber, request.PageSize, cancellationToken).ConfigureAwait(false);
        var mapped = result.Items.Select(UnitMapper.ToDto).ToArray();
        return new PagedResponse<UnitDto>(mapped, result.PageNumber, result.PageSize, result.TotalCount);
    }
}
