using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Common.Sorting;
using CustomerService.Application.Features.Customers.Queries.Common;
using CustomerService.Application.Features.LegalCustomers.Dtos;
using MediatR;

namespace CustomerService.Application.Features.LegalCustomers.Queries.GetPaged;

public sealed record GetLegalCustomersPagedQuery(
    int PageNumber,
    int PageSize,
    string? Phone = null,
    string? Code = null,
    string? EconomicCode = null,
    string? CompanyName = null,
    string? Title = null,
    CustomerSortField SortBy = CustomerSortField.CompanyName,
    SortDirection SortDirection = SortDirection.Asc) : IRequest<PagedResponse<LegalCustomerDto>>;
