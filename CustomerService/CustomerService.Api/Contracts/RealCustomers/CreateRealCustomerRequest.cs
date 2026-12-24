using System;
using CustomerService.Application.Features.RealCustomers.Commands.Create;

namespace CustomerService.Api.Contracts.RealCustomers;

public sealed class CreateRealCustomerRequest
{
    public string FirstName { get; init; } = string.Empty;
    public string? LastName { get; init; }
    public string? PhoneNumber { get; init; }
    public DateTimeOffset? BirthDate { get; init; }
    public string? NationalId { get; init; }
    public string? Email { get; init; }
    public Guid? CategoryId { get; init; }

    /// <summary>Street address, and the city/province/postal code it belongs to; stored as the customer's main address.</summary>
    public string? Address { get; init; }
    public string? City { get; init; }
    public string? Province { get; init; }
    public string? PostalCode { get; init; }

    public CreateRealCustomerCommand ToCommand()
        => new(
            FirstName,
            LastName,
            PhoneNumber,
            BirthDate,
            NationalId,
            Email,
            CategoryId,
            Address,
            City,
            Province,
            PostalCode);
}
