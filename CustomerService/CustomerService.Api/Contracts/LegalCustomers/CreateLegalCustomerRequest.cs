using System;
using CustomerService.Application.Features.LegalCustomers.Commands.Create;

namespace CustomerService.Api.Contracts.LegalCustomers;

public sealed class CreateLegalCustomerRequest
{
    public string CompanyName { get; init; } = string.Empty;
    public string? EconomicCode { get; init; }
    public string? Email { get; init; }
    public Guid? CategoryId { get; init; }

    public CreateLegalCustomerCommand ToCommand()
        => new(
            (CompanyName ?? string.Empty).Trim(),
            EconomicCode,
            Email,
            CategoryId);
}
