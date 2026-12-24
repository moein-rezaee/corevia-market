using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.Sepidar.Helpers;
using CatalogService.Infrastructure.Sepidar.Models;

namespace CatalogService.Infrastructure.Sepidar.Mappers;

internal static class UnitMapper
{
    public static Unit ToDomain(SepidarUnitResponse response)
        => new()
        {
            Id = SepidarBusinessId.Unit(response.UnitID),
            Title = response.Title
        };
}
