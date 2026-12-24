using CustomerService.Domain.Entities;
using CustomerService.Infrastructure.SepidarDB.Helpers;
using CustomerService.Infrastructure.SepidarDB.Models;

namespace CustomerService.Infrastructure.SepidarDB.Mappers;

internal static class GroupingMapper
{
	public static CustomerCategory ToDomain(GroupingEntity entity)
	{
		return new CustomerCategory
		{
			Id = SepidarBusinessId.Category(entity.GroupingId),
			Title = entity.Title,
			Code = long.TryParse(entity.Code, out var code) ? code : 0
		};
	}

	public static IReadOnlyCollection<CustomerCategory> ToDomain(IEnumerable<GroupingEntity> entities)
	    => entities.Select(ToDomain).ToArray();
}
