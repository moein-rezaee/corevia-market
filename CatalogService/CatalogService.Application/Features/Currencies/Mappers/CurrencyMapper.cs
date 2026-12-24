using CatalogService.Application.Features.Currencies.Dtos;
using CatalogService.Domain.Entities;

namespace CatalogService.Application.Features.Currencies.Mappers;

public static class CurrencyMapper
{
    public static CurrencyDto ToDto(Currency currency)
    {
        return new CurrencyDto(currency.Id, currency.Title, currency.IsMain, currency.PrecisionCount);
    }
}
