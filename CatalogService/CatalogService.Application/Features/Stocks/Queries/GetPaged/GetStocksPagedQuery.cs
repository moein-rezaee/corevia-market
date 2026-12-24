using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Features.Stocks.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Stocks.Queries.GetPaged;

public sealed record GetStocksPagedQuery(int PageNumber, int PageSize) : IRequest<PagedResponse<StockDto>>;
