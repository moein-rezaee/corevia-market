using CustomerService.Domain.Common;

namespace CustomerService.Application.Common.Pagination;

public static class PaginationMapper
{
    public static PagedResponse<T> FromDomain<T>(PagedResult<T> result)
    {
        return new PagedResponse<T>(result.Items, result.PageNumber, result.PageSize, result.TotalCount);
    }
}
