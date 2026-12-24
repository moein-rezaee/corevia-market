using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Common.Sorting;
using CustomerService.Application.Features.Customers.Dtos;
using CustomerService.Application.Features.Customers.Queries.Common;
using MediatR;

namespace CustomerService.Application.Features.Customers.Queries.GetPaged;

public sealed record GetCustomersPagedQuery(
    int PageNumber,
    int PageSize,
    string? Phone = null,
    string? Email = null,
    string? Code = null,
    string? NationalId = null,
    string? EconomicCode = null,
    string? FirstName = null,
    string? LastName = null,
    string? CompanyName = null,
    CustomerSortField SortBy = CustomerSortField.FirstName,
    CustomerService.Application.Common.Sorting.SortDirection SortDirection = CustomerService.Application.Common.Sorting.SortDirection.Asc,
    bool Exact = false) : IRequest<PagedResponse<CustomerDto>>;
