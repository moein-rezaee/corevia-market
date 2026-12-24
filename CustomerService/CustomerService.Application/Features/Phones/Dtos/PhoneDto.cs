using CustomerService.Domain.Entities;

namespace CustomerService.Application.Features.Phones.Dtos;

public sealed record PhoneDto(Guid? Id, Guid? CustomerId, string Number, bool IsPrimary, string? Description, CustomerPhoneType? Type);
