using CustomerService.Application.Features.RealCustomers.Dtos;
using MediatR;

namespace CustomerService.Application.Features.RealCustomers.Commands.Update;

public sealed record UpdateRealCustomerCommand(
    Guid Id,
    string FirstName,
    string? LastName,
    DateTimeOffset? BirthDate,
    string? NationalId,
    string? Email,
    Guid? CategoryId) : IRequest<RealCustomerDto>;
