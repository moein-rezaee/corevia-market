using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.Sepidar.Helpers;
using CatalogService.Infrastructure.Sepidar.Models;

namespace CatalogService.Infrastructure.Sepidar.Mappers;

internal static class CurrencyMapper
{
    public static Currency ToDomain(SepidarCurrencyResponse response)
        => new()
        {
            Id = SepidarBusinessId.Currency(response.CurrencyID),
            Title = response.Title,
            IsMain = response.IsMain,
            PrecisionCount = response.PrecisionCount
        };
}
