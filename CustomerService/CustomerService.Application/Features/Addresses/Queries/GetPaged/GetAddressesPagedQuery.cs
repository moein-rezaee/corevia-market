using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Features.Addresses.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Addresses.Queries.GetPaged;

public sealed record GetAddressesPagedQuery(int PageNumber, int PageSize) : IRequest<PagedResponse<AddressDto>>;
