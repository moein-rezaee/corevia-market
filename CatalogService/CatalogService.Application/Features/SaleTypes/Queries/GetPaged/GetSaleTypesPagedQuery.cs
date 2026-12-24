using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Features.SaleTypes.Dtos;
using MediatR;

namespace CatalogService.Application.Features.SaleTypes.Queries.GetPaged;

public sealed record GetSaleTypesPagedQuery(int PageNumber, int PageSize) : IRequest<PagedResponse<SaleTypeDto>>;
