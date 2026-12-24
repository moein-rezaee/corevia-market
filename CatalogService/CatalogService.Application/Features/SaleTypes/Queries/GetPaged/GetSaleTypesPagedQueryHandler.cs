using System.Linq;
using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Features.SaleTypes.Dtos;
using CatalogService.Application.Features.SaleTypes.Mappers;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.SaleTypes.Queries.GetPaged;

public sealed class GetSaleTypesPagedQueryHandler : IRequestHandler<GetSaleTypesPagedQuery, PagedResponse<SaleTypeDto>>
{
    private readonly ISaleTypeRepository _repository;

    public GetSaleTypesPagedQueryHandler(ISaleTypeRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResponse<SaleTypeDto>> Handle(GetSaleTypesPagedQuery request, CancellationToken cancellationToken)
    {
        var result = await _repository.GetPagedAsync(request.PageNumber, request.PageSize, cancellationToken).ConfigureAwait(false);
        var mapped = result.Items.Select(SaleTypeMapper.ToDto).ToArray();
        return new PagedResponse<SaleTypeDto>(mapped, result.PageNumber, result.PageSize, result.TotalCount);
    }
}
