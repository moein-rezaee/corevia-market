namespace CatalogService.Application.Features.Defaults.Dtos;

/// <summary>
/// Default values used by OrderService.
/// </summary>
public sealed record DefaultsDto(
    string? DefaultCurrencyId,
    string? DefaultStockId,
    string? DefaultSaleTypeId,
    string? DefaultWalletTopUpItemId
);
