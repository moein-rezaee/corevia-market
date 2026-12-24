using CustomerService.Application.Features.Categories.Dtos;
using CustomerService.Domain.Entities;

namespace CustomerService.Application.Features.Categories.Mappers;

public static class CategoryMapper
{
    public static CategoryDto ToDto(CustomerCategory category)
    {
        var id = Guid.TryParse(category.Id, out var guid) ? guid : Guid.Empty;
        return new CategoryDto(id, category.Title, category.Code);
    }

    public static CustomerCategory ToDomain(CategoryDto dto)
        => new()
        {
            Id = dto.Id.ToString(),
            Title = dto.Title,
            Code = dto.Code
        };
}
