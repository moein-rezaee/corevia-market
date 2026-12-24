using System;
using CustomerService.Application.Features.LegalCustomers.Commands.Update;

namespace CustomerService.Api.Contracts.LegalCustomers;

public sealed class UpdateLegalCustomerRequest
{
    public string CompanyName { get; init; } = string.Empty;
    public string? EconomicCode { get; init; }
    public string? Email { get; init; }
    public Guid? CategoryId { get; init; }

    public UpdateLegalCustomerCommand ToCommand(Guid id)
        => new(
            id,
            (CompanyName ?? string.Empty).Trim(),
            EconomicCode,
            Email,
            CategoryId);
}
