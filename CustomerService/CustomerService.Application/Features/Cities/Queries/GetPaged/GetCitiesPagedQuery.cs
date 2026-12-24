using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Features.Cities.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Cities.Queries.GetPaged;

public sealed record GetCitiesPagedQuery(int PageNumber, int PageSize) : IRequest<PagedResponse<CityDto>>;
