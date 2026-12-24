using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.SepidarDB.Helpers;
using CatalogService.Infrastructure.SepidarDB.Models;

namespace CatalogService.Infrastructure.SepidarDB.Mappers;

internal static class SaleTypeMapper
{
	public static SaleType ToDomain(SaleTypeEntity entity)
	{
		return new SaleType
		{
			Id = SepidarBusinessId.SaleType(entity.SaleTypeId),
			Title = entity.Title,
			Market = MapMarket(entity.SaleTypeMarket),
			IsAvailable = true
		};
	}

	private static SaleTypeMarket MapMarket(int value)
	{
		return value switch
		{
			1 => SaleTypeMarket.Domestic,
			2 => SaleTypeMarket.Export,
			_ => SaleTypeMarket.Domestic
		};
	}

	public static IReadOnlyCollection<SaleType> ToDomain(IEnumerable<SaleTypeEntity> entities)
	{
		return entities.Select(ToDomain).ToArray();
	}
}
