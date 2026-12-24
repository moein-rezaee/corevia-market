using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Features.Units.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Units.Queries.GetPaged;

public sealed record GetUnitsPagedQuery(int PageNumber, int PageSize) : IRequest<PagedResponse<UnitDto>>;
