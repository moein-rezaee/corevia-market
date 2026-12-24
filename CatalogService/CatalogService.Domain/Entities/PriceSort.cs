using CatalogService.Domain.Common;

namespace CatalogService.Domain.Entities;

public sealed record PriceSort(PriceSortField Field, SortDirection Direction);
