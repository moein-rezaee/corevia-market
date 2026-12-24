using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.SepidarDB.Helpers;
using CatalogService.Infrastructure.SepidarDB.Models;

namespace CatalogService.Infrastructure.SepidarDB.Mappers;

internal static class CurrencyMapper
{
	public static Currency ToDomain(CurrencyEntity entity)
	{
		return new Currency
		{
			Id = SepidarBusinessId.Currency(entity.CurrencyId),
			Title = entity.Title,
			IsMain = entity.ExchangeUnit == 1,
			PrecisionCount = entity.PrecisionCount
		};
	}

	public static IReadOnlyCollection<Currency> ToDomain(IEnumerable<CurrencyEntity> entities)
	{
		return entities.Select(ToDomain).ToArray();
	}
}
