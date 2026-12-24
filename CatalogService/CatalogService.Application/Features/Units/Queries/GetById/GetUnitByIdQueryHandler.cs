using CatalogService.Application.Features.Units.Dtos;
using CatalogService.Application.Features.Units.Mappers;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Units.Queries.GetById;

public sealed class GetUnitByIdQueryHandler : IRequestHandler<GetUnitByIdQuery, UnitDto?>
{
    private readonly IUnitRepository _repository;

    public GetUnitByIdQueryHandler(IUnitRepository repository)
    {
        _repository = repository;
    }

    public async Task<UnitDto?> Handle(GetUnitByIdQuery request, CancellationToken cancellationToken)
    {
        var unit = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        return unit is null ? null : UnitMapper.ToDto(unit);
    }
}
