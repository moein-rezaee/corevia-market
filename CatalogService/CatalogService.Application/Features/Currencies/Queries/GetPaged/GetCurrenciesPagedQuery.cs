using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Features.Currencies.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Currencies.Queries.GetPaged;

public sealed record GetCurrenciesPagedQuery(int PageNumber, int PageSize) : IRequest<PagedResponse<CurrencyDto>>;
