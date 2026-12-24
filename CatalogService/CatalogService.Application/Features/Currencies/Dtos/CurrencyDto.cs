namespace CatalogService.Application.Features.Currencies.Dtos;

public sealed record CurrencyDto(string Id, string Title, bool IsMain, int PrecisionCount);
