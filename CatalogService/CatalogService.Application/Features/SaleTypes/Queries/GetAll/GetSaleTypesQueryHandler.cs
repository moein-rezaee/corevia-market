using System.Linq;
using CatalogService.Application.Features.SaleTypes.Dtos;
using CatalogService.Application.Features.SaleTypes.Mappers;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.SaleTypes.Queries.GetAll;

public sealed class GetSaleTypesQueryHandler : IRequestHandler<GetSaleTypesQuery, IReadOnlyCollection<SaleTypeDto>>
{
    private readonly ISaleTypeRepository _repository;

    public GetSaleTypesQueryHandler(ISaleTypeRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyCollection<SaleTypeDto>> Handle(GetSaleTypesQuery request, CancellationToken cancellationToken)
    {
        var saleTypes = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return saleTypes.Select(SaleTypeMapper.ToDto).ToArray();
    }
}
