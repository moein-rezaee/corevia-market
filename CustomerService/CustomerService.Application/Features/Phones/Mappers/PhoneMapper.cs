using CustomerService.Application.Features.Phones.Dtos;
using CustomerService.Domain.Entities;

namespace CustomerService.Application.Features.Phones.Mappers;

public static class PhoneMapper
{
    public static PhoneDto ToDto(CustomerPhone phone)
    {
        Guid? id = Guid.TryParse(phone.Id, out var g) ? g : (Guid?)null;
        Guid? customerId = Guid.TryParse(phone.CustomerId, out var cg) ? cg : (Guid?)null;
        return new PhoneDto(id, customerId, phone.Number, phone.IsPrimary, phone.Description, phone.Type);
    }

    public static CustomerPhone ToDomain(PhoneDto dto)
        => new()
        {
            Id = dto.Id?.ToString() ?? string.Empty,
            CustomerId = dto.CustomerId?.ToString(),
            Number = dto.Number,
            IsPrimary = dto.IsPrimary,
            Description = dto.Description,
            Type = dto.Type
        };
}
