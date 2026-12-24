using CustomerService.Api.Contracts.Cities;
using CustomerService.Application.Common.Pagination;
using CustomerService.Api.Contracts.Common;
using CustomerService.Application.Features.Cities.Commands.Create;
using CustomerService.Application.Features.Cities.Commands.Update;
using CustomerService.Application.Features.Cities.Commands.Delete;
using CustomerService.Application.Features.Cities.Dtos;
using CustomerService.Application.Features.Cities.Queries.GetById;
using CustomerService.Application.Features.Cities.Queries.GetPaged;
using CustomerService.Application.Features.Cities.Queries.GetByProvince;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
[Authorize(Policy = "CustomerSelf")]
public sealed class CityController : ControllerBase
{
    private readonly IMediator _mediator;

    public CityController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [AllowAnonymous]
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(CityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetCityByIdQuery(id), cancellationToken).ConfigureAwait(false);
        return result is null ? NotFound() : Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("Paged")]
    [ProducesResponseType(typeof(PagedResponse<CityDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaged([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetCitiesPagedQuery(pageNumber, pageSize), cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("ByProvince/{provinceId}")]
    [ProducesResponseType(typeof(IReadOnlyCollection<CityDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByProvince(Guid provinceId, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetCitiesByProvinceQuery(provinceId), cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateCityRequest request, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(request.ToCommand(), cancellationToken).ConfigureAwait(false);
        var payload = new IdResponse(result.Id);
        return CreatedAtAction(nameof(GetById), new { id = payload.Id }, payload);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCityRequest request, CancellationToken cancellationToken)
    {
        _ = await _mediator.Send(request.ToCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteCityCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }
}
