using System;
using System.Linq;
using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Common.Sorting;
using CustomerService.Application.Features.Customers.Queries.Common;
using CustomerService.Application.Features.RealCustomers.Dtos;
using CustomerService.Application.Features.RealCustomers.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.RealCustomers.Queries.GetPaged;

public sealed class GetRealCustomersPagedQueryHandler : IRequestHandler<GetRealCustomersPagedQuery, PagedResponse<RealCustomerDto>>
{
	private readonly ICustomerRepository _repository;

	public GetRealCustomersPagedQueryHandler(ICustomerRepository repository)
	{
		_repository = repository;
	}

	public async Task<PagedResponse<RealCustomerDto>> Handle(GetRealCustomersPagedQuery request, CancellationToken cancellationToken)
	{
		var customers = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);

		var filtered = CustomerQueryHelper.ApplyFilters(
		    customers,
		    new CustomerSearchCriteria(
		        CustomerType.RealCustomer,
		        request.Phone,
		        Email: null,
		        request.Code,
		        request.NationalId,
		        EconomicCode: null,
		        request.FirstName,
		        request.LastName,
		        Title: null,
		        CompanyName: null));

		var sorted = CustomerQueryHelper.ApplySorting(filtered, request.SortBy, request.SortDirection);
		var materialized = sorted.ToArray();
		var total = materialized.Length;
		var skip = Math.Max((request.PageNumber - 1) * request.PageSize, 0);

		var pageItems = materialized
		    .Skip(skip)
		    .Take(request.PageSize)
		    .Select(RealCustomerMapper.ToDto)
		    .ToArray();

		return new PagedResponse<RealCustomerDto>(pageItems, request.PageNumber, request.PageSize, total);
	}
}
