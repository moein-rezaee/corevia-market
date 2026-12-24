using CustomerService.Application.Features.LegalCustomers.Dtos;
using MediatR;

namespace CustomerService.Application.Features.LegalCustomers.Commands.Update;

public sealed record UpdateLegalCustomerCommand(
    Guid Id,
    string CompanyName,
    string? EconomicCode,
    string? Email,
    Guid? CategoryId) : IRequest<LegalCustomerDto>;
