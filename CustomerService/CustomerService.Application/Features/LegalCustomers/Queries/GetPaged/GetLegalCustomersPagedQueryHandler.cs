using System;
using System.Linq;
using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Common.Sorting;
using CustomerService.Application.Features.Customers.Queries.Common;
using CustomerService.Application.Features.LegalCustomers.Dtos;
using CustomerService.Application.Features.LegalCustomers.Mappers;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using MediatR;

namespace CustomerService.Application.Features.LegalCustomers.Queries.GetPaged;

public sealed class GetLegalCustomersPagedQueryHandler : IRequestHandler<GetLegalCustomersPagedQuery, PagedResponse<LegalCustomerDto>>
{
	private readonly ICustomerRepository _repository;

	public GetLegalCustomersPagedQueryHandler(ICustomerRepository repository)
	{
		_repository = repository;
	}

	public async Task<PagedResponse<LegalCustomerDto>> Handle(GetLegalCustomersPagedQuery request, CancellationToken cancellationToken)
	{
		var customers = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);

		var filtered = CustomerQueryHelper.ApplyFilters(
		    customers,
		    new CustomerSearchCriteria(
		        CustomerType.LegalCustomer,
		        request.Phone,
		        Email: null,
		        request.Code,
		        NationalId: null,
		        request.EconomicCode,
		        FirstName: null,
		        LastName: null,
		        request.Title,
		        request.CompanyName));

		var sorted = CustomerQueryHelper.ApplySorting(filtered, request.SortBy, request.SortDirection);
		var materialized = sorted.ToArray();
		var total = materialized.Length;
		var skip = Math.Max((request.PageNumber - 1) * request.PageSize, 0);

		var pageItems = materialized
		    .Skip(skip)
		    .Take(request.PageSize)
		    .Select(LegalCustomerMapper.ToDto)
		    .ToArray();

		return new PagedResponse<LegalCustomerDto>(pageItems, request.PageNumber, request.PageSize, total);
	}
}
