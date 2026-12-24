using System.Linq;
using CatalogService.Application.Features.Units.Dtos;
using CatalogService.Application.Features.Units.Mappers;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Units.Queries.GetAll;

public sealed class GetUnitsQueryHandler : IRequestHandler<GetUnitsQuery, IReadOnlyCollection<UnitDto>>
{
    private readonly IUnitRepository _repository;

    public GetUnitsQueryHandler(IUnitRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyCollection<UnitDto>> Handle(GetUnitsQuery request, CancellationToken cancellationToken)
    {
        var units = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return units.Select(UnitMapper.ToDto).ToArray();
    }
}
