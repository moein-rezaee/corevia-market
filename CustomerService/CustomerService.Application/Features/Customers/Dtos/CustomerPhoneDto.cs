using CustomerService.Domain.Entities;

namespace CustomerService.Application.Features.Customers.Dtos;

public sealed record CustomerPhoneDto(
    Guid? Id,
    Guid? CustomerId,
    string Number,
    bool IsPrimary,
    string? Description,
    CustomerPhoneType? Type);
