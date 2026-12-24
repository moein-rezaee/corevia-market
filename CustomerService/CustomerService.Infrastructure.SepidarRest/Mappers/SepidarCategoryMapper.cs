using CustomerService.Domain.Entities;
using CustomerService.Infrastructure.Sepidar.Helpers;
using CustomerService.Infrastructure.Sepidar.Models;

namespace CustomerService.Infrastructure.Sepidar.Mappers;

internal static class SepidarCategoryMapper
{
    public static CustomerCategory ToDomain(SepidarCustomerCategoryModel model)
    {
        return new CustomerCategory
        {
            Id = SepidarBusinessId.Category(model.Id),
            Title = model.Title,
            Code = model.Code ?? 0
        };
    }
}
