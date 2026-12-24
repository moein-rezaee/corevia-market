using System.Security.Claims;
using CustomerService.Api.Contracts.Common;
using CustomerService.Api.Contracts.Me;
using CustomerService.Application.Features.Addresses.Commands.Create;
using CustomerService.Application.Features.Addresses.Commands.Update;
using CustomerService.Application.Features.Addresses.Commands.Delete;
using CustomerService.Application.Features.Customers.Dtos;
using CustomerService.Application.Features.RealCustomers.Commands.Update;
using CustomerService.Application.Features.LegalCustomers.Commands.Update;
using CustomerService.Application.Features.Customers.Queries.GetByPhone;
using CustomerService.Application.Features.Profiles.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CustomerService.Domain.Entities;
using ErrorHandling.Core.Exceptions;

namespace CustomerService.Api.Controllers;

[ApiController]
[Route("v1/api/Me")]
[Authorize(Policy = "CustomerSelf")]
public sealed class MeController : ControllerBase
{
    private readonly IMediator _mediator;

    public MeController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("Customer")]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    // Unlike CustomerController's ByPhone contract (which must stay cache-only for synchronous
    // consumers like Basket checkout), this is the user's own profile read: it should include
    // balance by default. The repository still bounds the live Sepidar hydration to a fixed
    // budget, so this never blocks indefinitely.
    public async Task<IActionResult> GetCustomer([FromQuery] bool fresh = true, CancellationToken cancellationToken = default)
    {
        var phone = GetCurrentUserPhone();
        if (string.IsNullOrWhiteSpace(phone))
        {
            return NotFound();
        }

        var result = await _mediator.Send(new GetCustomerByPhoneQuery(phone, fresh), cancellationToken).ConfigureAwait(false);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("ProfileStatus")]
    [ProducesResponseType(typeof(MeProfileStatusResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProfileStatus(CancellationToken cancellationToken)
    {
        var phone = GetCurrentUserPhone();
        if (string.IsNullOrWhiteSpace(phone))
        {
            return Ok(new MeProfileStatusResponse(
                PhoneVerified: false,
                HasCustomer: false,
                IsProfileComplete: false,
                RequiredAction: "verify_phone",
                CustomerType: null,
                IsCustomerTypeEditable: false));
        }

        var customer = await _mediator.Send(new GetCustomerByPhoneQuery(phone), cancellationToken).ConfigureAwait(false);
        if (customer is null)
        {
            return Ok(new MeProfileStatusResponse(
                PhoneVerified: true,
                HasCustomer: false,
                IsProfileComplete: false,
                RequiredAction: "signup",
                CustomerType: null,
                IsCustomerTypeEditable: false));
        }

        var isComplete = customer.CustomerType.HasValue && customer.Addresses.Any();
        return Ok(new MeProfileStatusResponse(
            PhoneVerified: true,
            HasCustomer: true,
            IsProfileComplete: isComplete,
            RequiredAction: isComplete ? "none" : "complete_profile",
            CustomerType: customer.CustomerType,
            IsCustomerTypeEditable: false));
    }

    [HttpPost("Customer")]
    [ProducesResponseType(typeof(SignupProfileDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Signup([FromBody] MeSignupRequest request, CancellationToken cancellationToken)
    {
        var phone = GetCurrentUserPhone();
        if (string.IsNullOrWhiteSpace(phone))
        {
            return NotFound();
        }

        var result = await _mediator.Send(request.ToCommand(phone), cancellationToken).ConfigureAwait(false);
        return CreatedAtAction(nameof(GetCustomer), new { }, result);
    }

    [HttpPut("Customer")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateCustomer([FromBody] MeCustomerRequest request, CancellationToken cancellationToken)
    {
        var phone = GetCurrentUserPhone();
        if (string.IsNullOrWhiteSpace(phone))
        {
            return NotFound(new { message = "شماره تماس تاییدشده برای حساب شما پیدا نشد. لطفاً دوباره وارد حساب شوید." });
        }

        var customer = await _mediator.Send(new GetCustomerByPhoneQuery(phone, Fresh: true), cancellationToken).ConfigureAwait(false)
            ?? await _mediator.Send(new GetCustomerByPhoneQuery(phone), cancellationToken).ConfigureAwait(false);
        if (customer is null)
        {
            return NotFound(new { message = "پروفایل مشتری برای شماره تماس حساب شما پیدا نشد. لطفاً تکمیل پروفایل را انجام دهید یا با پشتیبانی تماس بگیرید." });
        }

        if (request.CustomerType.HasValue && request.CustomerType != customer.CustomerType)
        {
            throw new BadRequestException("Customer type cannot be changed from profile edit.", "customer_type_immutable");
        }

        var targetType = customer.CustomerType;
        if (targetType is null)
        {
            return BadRequest(new { message = "نوع حساب کاربری شما مشخص نیست. لطفاً با پشتیبانی تماس بگیرید." });
        }

        // تشخیص/تغییر نوع مشتری و اعمال به‌روزرسانی مناسب
        if (targetType == CustomerType.RealCustomer)
        {
            var command = new UpdateRealCustomerCommand(
                customer.Id,
                request.FirstName,
                request.LastName,
                customer.BirthDate,
                request.NationalId,
                request.Email,
                request.CategoryId);

            _ = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        }
        else if (targetType == CustomerType.LegalCustomer)
        {
            // برای مشتری حقوقی، CompanyName و EconomicCode ضروری‌اند؛ FirstName/LastName در این حالت نادیده گرفته می‌شوند.
            var companyName = request.CompanyName ?? customer.CompanyName ?? string.Empty;

            var command = new UpdateLegalCustomerCommand(
                customer.Id,
                companyName,
                request.EconomicCode ?? customer.EconomicCode,
                request.Email ?? customer.Email,
                request.CategoryId);

            _ = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            // نوع مشتری ناشناخته یا خالی است
            return BadRequest(new { message = "نوع حساب کاربری شما مشخص نیست. لطفاً با پشتیبانی تماس بگیرید." });
        }

        return NoContent();
    }

    [HttpGet("Addresses")]
    public async Task<IActionResult> GetAddresses(CancellationToken cancellationToken)
    {
        var phone = GetCurrentUserPhone();
        if (string.IsNullOrWhiteSpace(phone))
        {
            return NotFound();
        }

        var customer = await _mediator.Send(new GetCustomerByPhoneQuery(phone), cancellationToken).ConfigureAwait(false);
        if (customer is null)
        {
            return NotFound();
        }

        return Ok(customer.Addresses);
    }

    [HttpPost("Addresses")]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateAddress([FromBody] MeAddressRequest request, CancellationToken cancellationToken)
    {
        var phone = GetCurrentUserPhone();
        if (string.IsNullOrWhiteSpace(phone))
        {
            return NotFound();
        }

        var customer = await _mediator.Send(new GetCustomerByPhoneQuery(phone), cancellationToken).ConfigureAwait(false);
        if (customer is null)
        {
            return NotFound();
        }

        var command = new CreateAddressCommand(
            customer.Id,
            request.Title,
            request.CityId,
            request.Address,
            request.PostalCode,
            request.IsMain,
            request.Description,
            request.Latitude,
            request.Longitude);

        var created = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        var payload = new IdResponse(created.Id);
        return CreatedAtAction(nameof(GetAddresses), new { }, payload);
    }

    [HttpPut("Addresses/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateAddress(Guid id, [FromBody] MeAddressRequest request, CancellationToken cancellationToken)
    {
        var phone = GetCurrentUserPhone();
        if (string.IsNullOrWhiteSpace(phone))
        {
            return NotFound();
        }

        var customer = await _mediator.Send(new GetCustomerByPhoneQuery(phone), cancellationToken).ConfigureAwait(false);
        if (customer is null)
        {
            return NotFound();
        }

        var command = new UpdateAddressCommand(
            id,
            customer.Id,
            request.Title,
            request.CityId,
            request.Address,
            request.PostalCode,
            request.IsMain,
            request.Description,
            request.Latitude,
            request.Longitude);

        _ = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpDelete("Addresses/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAddress(Guid id, CancellationToken cancellationToken)
    {
        _ = GetCurrentUserPhone(); // احراز هویت وجود دارد؛ مالکیت در لایه پایین بررسی می‌شود در صورت نیاز.
        await _mediator.Send(new DeleteAddressCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    private string? GetCurrentUserPhone()
    {
        return User.FindFirstValue("phone");
    }
}
