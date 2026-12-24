using System;
using CustomerService.Application.Features.RealCustomers.Commands.Update;

namespace CustomerService.Api.Contracts.RealCustomers;

public sealed class UpdateRealCustomerRequest
{
    public string FirstName { get; init; } = string.Empty;
    public string? LastName { get; init; }
    public DateTimeOffset? BirthDate { get; init; }
    public string? NationalId { get; init; }
    public string? Email { get; init; }
    public Guid? CategoryId { get; init; }

    public UpdateRealCustomerCommand ToCommand(Guid id)
        => new(
            id,
            FirstName,
            LastName,
            BirthDate,
            NationalId,
            Email,
            CategoryId);
}
