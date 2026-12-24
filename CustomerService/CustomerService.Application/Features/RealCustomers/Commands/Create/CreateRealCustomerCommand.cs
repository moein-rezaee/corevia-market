using CustomerService.Application.Features.RealCustomers.Dtos;
using MediatR;

namespace CustomerService.Application.Features.RealCustomers.Commands.Create;

public sealed record CreateRealCustomerCommand(
    string FirstName,
    string? LastName,
    string? PhoneNumber,
    DateTimeOffset? BirthDate,
    string? NationalId,
    string? Email,
    Guid? CategoryId,
    string? Address = null,
    string? City = null,
    string? Province = null,
    string? PostalCode = null) : IRequest<RealCustomerDto>;
