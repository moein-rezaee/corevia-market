using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Common.Sorting;
using CustomerService.Application.Features.Customers.Queries.Common;
using CustomerService.Application.Features.RealCustomers.Dtos;
using MediatR;

namespace CustomerService.Application.Features.RealCustomers.Queries.GetPaged;

public sealed record GetRealCustomersPagedQuery(
    int PageNumber,
    int PageSize,
    string? Phone = null,
    string? Code = null,
    string? NationalId = null,
    string? FirstName = null,
    string? LastName = null,
    CustomerSortField SortBy = CustomerSortField.FirstName,
    SortDirection SortDirection = SortDirection.Asc) : IRequest<PagedResponse<RealCustomerDto>>;
