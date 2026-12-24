using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Features.Provinces.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Provinces.Queries.GetPaged;

public sealed record GetProvincesPagedQuery(int PageNumber, int PageSize) : IRequest<PagedResponse<ProvinceDto>>;
