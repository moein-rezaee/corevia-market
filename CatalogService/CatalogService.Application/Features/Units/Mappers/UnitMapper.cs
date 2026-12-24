using CatalogService.Application.Features.Units.Dtos;
using CatalogService.Domain.Entities;

namespace CatalogService.Application.Features.Units.Mappers;

public static class UnitMapper
{
    public static UnitDto ToDto(Unit unit)
    {
        return new UnitDto(unit.Id, unit.Title);
    }
}
