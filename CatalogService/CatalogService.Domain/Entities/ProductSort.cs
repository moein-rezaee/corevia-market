using CatalogService.Domain.Common;

namespace CatalogService.Domain.Entities;

public sealed record ProductSort(ProductSortField Field, SortDirection Direction);

public enum ProductSortField
{
    Title = 1,
    Code = 2,
    PriceValue = 3,
    Weight = 4,
    Volume = 5,
    TaxRate = 6,
    DutyRate = 7,
    Stock = 8
}
