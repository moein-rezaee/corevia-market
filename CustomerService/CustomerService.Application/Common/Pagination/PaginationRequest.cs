namespace CustomerService.Application.Common.Pagination;

public sealed record PaginationRequest(int PageNumber = 1, int PageSize = 20)
{
    public int PageNumber { get; } = Math.Max(PageNumber, 1);
    public int PageSize { get; } = Math.Clamp(PageSize, 1, 100);
}
