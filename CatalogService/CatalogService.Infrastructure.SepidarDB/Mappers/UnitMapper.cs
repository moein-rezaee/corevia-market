using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.SepidarDB.Helpers;
using CatalogService.Infrastructure.SepidarDB.Models;

namespace CatalogService.Infrastructure.SepidarDB.Mappers;

internal static class UnitMapper
{
	public static Unit ToDomain(UnitEntity entity)
	{
		return new Unit
		{
			Id = SepidarBusinessId.Unit(entity.UnitId),
			Title = entity.Title
		};
	}

	public static IReadOnlyCollection<Unit> ToDomain(IEnumerable<UnitEntity> entities)
	{
		return entities.Select(ToDomain).ToArray();
	}
}
