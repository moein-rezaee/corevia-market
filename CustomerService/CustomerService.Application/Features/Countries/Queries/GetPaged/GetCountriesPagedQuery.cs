using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Features.Countries.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Countries.Queries.GetPaged;

public sealed record GetCountriesPagedQuery(int PageNumber, int PageSize) : IRequest<PagedResponse<CountryDto>>;
