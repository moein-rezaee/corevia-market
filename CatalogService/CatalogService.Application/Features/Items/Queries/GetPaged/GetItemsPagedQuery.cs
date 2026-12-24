using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Common.Sorting;
using CatalogService.Application.Features.Items.Dtos;
using CatalogService.Domain.Entities;
using MediatR;

namespace CatalogService.Application.Features.Items.Queries.GetPaged;

public sealed record GetItemsPagedQuery(
    string? Title,
    string? Code,
    string? Barcode,
    bool? IsActive,
    bool? IsSellable,
    ItemSortField SortBy,
    SortDirection SortDirection,
    int PageNumber = 1,
    int PageSize = 20) : IRequest<PagedResponse<ItemDto>>;
