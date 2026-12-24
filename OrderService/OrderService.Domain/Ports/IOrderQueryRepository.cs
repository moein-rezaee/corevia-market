using OrderService.Domain.Entities;

namespace OrderService.Domain.Ports;

public interface IOrderQueryRepository
{
    Task RefreshAsync(CancellationToken cancellationToken);
    Task<Order?> GetByIdAsync(string id, CancellationToken cancellationToken);
    Task<(IReadOnlyCollection<Order> Items, int TotalCount)> GetPagedAsync(
        string? customerId,
        OrderStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken);
}
