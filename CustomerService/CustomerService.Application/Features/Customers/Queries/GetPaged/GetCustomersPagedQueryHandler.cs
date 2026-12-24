using System;
using System.Linq;
using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Common.Sorting;
using CustomerService.Application.Features.Customers.Dtos;
using CustomerService.Application.Features.Customers.Mappers;
using CustomerService.Application.Features.Customers.Queries.Common;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.Customers.Queries.GetPaged;

public sealed class GetCustomersPagedQueryHandler : IRequestHandler<GetCustomersPagedQuery, PagedResponse<CustomerDto>>
{
	private readonly ICustomerRepository _repository;

	public GetCustomersPagedQueryHandler(ICustomerRepository repository)
	{
		_repository = repository;
	}

	public async Task<PagedResponse<CustomerDto>> Handle(GetCustomersPagedQuery request, CancellationToken cancellationToken)
	{
		// Narrow at the database first (national id / phone / name), then apply the exact same in-memory filters.
		var customers = await _repository
		    .GetCandidatesAsync(request.NationalId, request.Phone, request.FirstName, request.LastName, request.Exact, cancellationToken)
		    .ConfigureAwait(false);

		var filtered = CustomerQueryHelper.ApplyFilters(
		    customers,
		    new CustomerSearchCriteria(
		        CustomerType: null,
		        request.Phone,
		        request.Email,
		        request.Code,
		        request.NationalId,
		        request.EconomicCode,
		        request.FirstName,
		        request.LastName,
		        Title: null,
		        request.CompanyName));

		var sorted = CustomerQueryHelper.ApplySorting(filtered, request.SortBy, request.SortDirection);
		var materialized = sorted.ToArray();
		var total = materialized.Length;
		var skip = Math.Max((request.PageNumber - 1) * request.PageSize, 0);
		var pageItems = materialized
		    .Skip(skip)
		    .Take(request.PageSize)
		    .Select(CustomerMapper.ToDto)
		    .ToArray();

		return new PagedResponse<CustomerDto>(pageItems, request.PageNumber, request.PageSize, total);
	}
}
