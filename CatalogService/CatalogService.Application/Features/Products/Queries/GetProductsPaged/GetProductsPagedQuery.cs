using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Common.Sorting;
using CatalogService.Application.Features.Products.Dtos;
using CatalogService.Domain.Entities;
using MediatR;

namespace CatalogService.Application.Features.Products.Queries.GetProductsPaged;

public sealed record GetProductsPagedQuery(
    string? Title,
    string? Category,
    string? Code,
    decimal? MinPrice,
    decimal? MaxPrice,
    bool IncludeInactive,
    string? StockId,
    bool ApplyCurrentFiscalYear,
    ProductSortField SortBy,
    SortDirection SortDirection,
    int PageNumber,
    int PageSize,
    IReadOnlyCollection<Guid>? SaleTypeIds = null) : IRequest<PagedResponse<ProductDto>>;
