using CatalogService.Domain.Common;

namespace CatalogService.Domain.Entities;

public sealed record ItemSort(ItemSortField Field, SortDirection Direction);
