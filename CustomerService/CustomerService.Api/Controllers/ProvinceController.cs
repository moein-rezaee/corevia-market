using CustomerService.Api.Contracts.Provinces;
using CustomerService.Application.Common.Pagination;
using CustomerService.Api.Contracts.Common;
using CustomerService.Application.Features.Provinces.Commands.Create;
using CustomerService.Application.Features.Provinces.Commands.Update;
using CustomerService.Application.Features.Provinces.Commands.Delete;
using CustomerService.Application.Features.Provinces.Dtos;
using CustomerService.Application.Features.Provinces.Queries.GetById;
using CustomerService.Application.Features.Provinces.Queries.GetPaged;
using CustomerService.Application.Features.Provinces.Queries.GetByCountry;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
[Authorize(Policy = "CustomerSelf")]
public sealed class ProvinceController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProvinceController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [AllowAnonymous]
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ProvinceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetProvinceByIdQuery(id), cancellationToken).ConfigureAwait(false);
        return result is null ? NotFound() : Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("Paged")]
    [ProducesResponseType(typeof(PagedResponse<ProvinceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaged([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetProvincesPagedQuery(pageNumber, pageSize), cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("ByCountry/{countryId:guid}")]
    [ProducesResponseType(typeof(IReadOnlyCollection<ProvinceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCountry(Guid countryId, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetProvincesByCountryQuery(countryId), cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateProvinceRequest request, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(request.ToCommand(), cancellationToken).ConfigureAwait(false);
        var payload = new IdResponse(result.Id);
        return CreatedAtAction(nameof(GetById), new { id = payload.Id }, payload);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProvinceRequest request, CancellationToken cancellationToken)
    {
        _ = await _mediator.Send(request.ToCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteProvinceCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }
}
