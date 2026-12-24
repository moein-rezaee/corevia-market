using System;
using System.Collections.Generic;

namespace CatalogService.Domain.Entities;

public sealed record Product
{
    public string Id { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public bool IsSellable { get; init; }
    public ItemType ItemType { get; init; }
    public string NormalizedTitle { get; init; } = string.Empty;
    public string NormalizedTitleCompact { get; init; } = string.Empty;
    public IReadOnlyCollection<string> NormalizedTitleTokens { get; init; } = Array.Empty<string>();
    public string NormalizedCode { get; init; } = string.Empty;
    public string UnitTitle { get; init; } = string.Empty;
    public decimal Stock { get; init; }
    public bool HasStockSourceValue { get; init; } = true;
    public decimal? Weight { get; init; }
    public decimal? Volume { get; init; }
    public decimal? ConsumerFee { get; init; }
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
    public bool IsTaxExempt { get; init; }
    public decimal? TaxRate { get; init; }
    public decimal? DutyRate { get; init; }
    public bool BrokerSellable { get; init; }
    public IReadOnlyCollection<ProductPrice> Prices { get; init; } = Array.Empty<ProductPrice>();
    public IReadOnlyCollection<ProductMedia> Media { get; init; } = Array.Empty<ProductMedia>();
}
