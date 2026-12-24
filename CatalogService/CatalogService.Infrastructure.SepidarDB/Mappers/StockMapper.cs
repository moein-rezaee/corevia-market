using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.SepidarDB.Helpers;
using CatalogService.Infrastructure.SepidarDB.Models;

namespace CatalogService.Infrastructure.SepidarDB.Mappers;

internal static class StockMapper
{
	public static Stock ToDomain(StockEntity entity)
	{
		return new Stock
		{
			Id = SepidarBusinessId.Stock(entity.StockId),
			Code = entity.Code,
			Title = entity.Title,
			IsActive = entity.IsActive
		};
	}

	public static IReadOnlyCollection<Stock> ToDomain(IEnumerable<StockEntity> entities)
	{
		return entities.Select(ToDomain).ToArray();
	}
}
