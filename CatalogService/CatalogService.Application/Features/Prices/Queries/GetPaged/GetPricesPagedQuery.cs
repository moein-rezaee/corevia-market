using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Common.Sorting;
using CatalogService.Application.Features.Prices.Dtos;
using CatalogService.Domain.Entities;
using MediatR;

namespace CatalogService.Application.Features.Prices.Queries.GetPaged;

public sealed record GetPricesPagedQuery(
    string? SaleTypeId,
    string? ItemId,
    PriceSortField SortBy,
    SortDirection SortDirection,
    int PageNumber = 1,
    int PageSize = 20) : IRequest<PagedResponse<PriceDto>>;
