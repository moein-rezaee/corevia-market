using CustomerService.Application.Features.LegalCustomers.Dtos;
using MediatR;

namespace CustomerService.Application.Features.LegalCustomers.Commands.Create;

public sealed record CreateLegalCustomerCommand(
    string CompanyName,
    string? EconomicCode,
    string? Email,
    Guid? CategoryId) : IRequest<LegalCustomerDto>;
