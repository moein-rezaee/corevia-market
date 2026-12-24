using CustomerService.Application.Features.Phones.Dtos;
using CustomerService.Domain.Entities;
using MediatR;

namespace CustomerService.Application.Features.Phones.Commands.Create;

public sealed record CreatePhoneCommand(Guid? CustomerId, string Number, bool IsPrimary, string? Description, CustomerPhoneType? Type) : IRequest<PhoneDto>;
