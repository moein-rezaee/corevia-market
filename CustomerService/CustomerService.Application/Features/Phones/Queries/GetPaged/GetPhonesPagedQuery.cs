using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Features.Phones.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Phones.Queries.GetPaged;

public sealed record GetPhonesPagedQuery(int PageNumber, int PageSize) : IRequest<PagedResponse<PhoneDto>>;
