using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Common.Sorting;
using CustomerService.Application.Features.Customers.Dtos;
using CustomerService.Application.Features.Customers.Queries.Common;
using CustomerService.Application.Features.Customers.Queries.GetById;
using CustomerService.Application.Features.Customers.Queries.GetPaged;
using CustomerService.Application.Features.Customers.Queries.GetByPhone;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
[Authorize] // Base authorization - specific policies on each action
public sealed class CustomerController(IMediator mediator) : ControllerBase
{
	private readonly IMediator _mediator = mediator;

	[HttpGet("Debug/Claims")]
	public IActionResult GetClaims()
	{
		var claims = User.Claims.Select(c => new { c.Type, c.Value }).ToList();
		return Ok(new
		{
			IsAuthenticated = User.Identity?.IsAuthenticated,
			Claims = claims,
			HasRoleClaim = User.HasClaim("role", "SuperAdmin"),
			HasScopeClaim = User.HasClaim(c => c.Type == "scope" && c.Value.Contains("customer.read"))
		});
	}

	[HttpGet("{id}")]
	[Authorize(Policy = "SuperAdmin")]
	[ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
	{
		var result = await _mediator.Send(new GetCustomerByIdQuery(id), cancellationToken).ConfigureAwait(false);
		return result is null ? NotFound() : Ok(result);
	}

	[HttpGet("Paged")]
	[Authorize(Policy = "CustomerReadAccess")] // SuperAdmin OR M2M with customer.read scope
	[ProducesResponseType(typeof(PagedResponse<CustomerDto>), StatusCodes.Status200OK)]
	public async Task<IActionResult> GetPaged(
	    [FromQuery] int pageNumber = 1,
	    [FromQuery] int pageSize = 20,
	    [FromQuery] string? phone = null,
	    [FromQuery] string? email = null,
	    [FromQuery] string? code = null,
	    [FromQuery] string? nationalId = null,
	    [FromQuery] string? economicCode = null,
	    [FromQuery] string? firstName = null,
	    [FromQuery] string? lastName = null,
	    [FromQuery] string? companyName = null,
	    [FromQuery] CustomerSortField sortBy = CustomerSortField.FirstName,
	    [FromQuery] SortDirection sortDirection = SortDirection.Asc,
	    [FromQuery] bool exact = false,
	    CancellationToken cancellationToken = default)
	{
		var query = new GetCustomersPagedQuery(
		    pageNumber,
		    pageSize,
		    phone,
		    email,
		    code,
		    nationalId,
		    economicCode,
		    firstName,
		    lastName,
		    companyName,
		    sortBy,
		    sortDirection,
		    exact);

		var result = await _mediator.Send(query, cancellationToken).ConfigureAwait(false);
		return Ok(result);
	}

	[HttpGet("ByPhone/{phoneNumber}")]
	[Authorize(Policy = "CustomerReadAccess")] // SuperAdmin OR M2M with customer.read scope
	[ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<IActionResult> GetByPhone(
	    string phoneNumber,
	    [FromQuery] bool fresh = false,
	    CancellationToken cancellationToken = default)
	{
		var result = await _mediator.Send(new GetCustomerByPhoneQuery(phoneNumber, fresh), cancellationToken).ConfigureAwait(false);
		return result is null ? NotFound() : Ok(result);
	}
}
