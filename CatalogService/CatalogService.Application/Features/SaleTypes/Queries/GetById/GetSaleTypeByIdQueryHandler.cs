using CatalogService.Application.Features.SaleTypes.Dtos;
using CatalogService.Application.Features.SaleTypes.Mappers;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.SaleTypes.Queries.GetById;

public sealed class GetSaleTypeByIdQueryHandler : IRequestHandler<GetSaleTypeByIdQuery, SaleTypeDto?>
{
    private readonly ISaleTypeRepository _repository;

    public GetSaleTypeByIdQueryHandler(ISaleTypeRepository repository)
    {
        _repository = repository;
    }

    public async Task<SaleTypeDto?> Handle(GetSaleTypeByIdQuery request, CancellationToken cancellationToken)
    {
        var saleType = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        return saleType is null ? null : SaleTypeMapper.ToDto(saleType);
    }
}
