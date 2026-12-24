using System.Collections.Generic;

namespace CatalogService.Application.Features.Products.Dtos;

public sealed record ProductDto(
    string Id,
    string Code,
    string Title,
    bool IsActive,
    IReadOnlyCollection<ProductPriceDto> Prices,
    string Unit,
    decimal Stock,
    decimal? Weight,
    decimal? Volume,
    decimal? ConsumerFee,
    bool IsTaxExempt,
    decimal? TaxRate,
    decimal? DutyRate,
    bool BrokerSellable,
    IReadOnlyCollection<ProductMediaDto> Media,
    bool HasStockSourceValue = true);
