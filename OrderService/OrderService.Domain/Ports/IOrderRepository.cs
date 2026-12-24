using OrderService.Domain.Entities;

namespace OrderService.Domain.Ports;

public interface IOrderRepository
{
    Task<Order> CreateAsync(
        Guid? businessReferenceId,
        string? customerId,
        string? currencyId,
        string? saleTypeId,
        string? stockId,
        string? addressId,
        DeliveryMethod? deliveryMethod,
        PaymentMethod? paymentMethod,
        double totalAmount,
        IReadOnlyCollection<OrderItem> items,
        CancellationToken cancellationToken,
        string? description = null);
    Task<Order?> GetAsync(string id, CancellationToken cancellationToken);
    Task<Order?> GetByIdAsync(string id, CancellationToken cancellationToken);
    Task UpdateAsync(Order order, CancellationToken cancellationToken);
    Task CloseAsync(Order order, CancellationToken cancellationToken);
    Task UnCloseAsync(Order order, CancellationToken cancellationToken);
    Task CloseBatchAsync(IReadOnlyCollection<Order> orders, CancellationToken cancellationToken);
    Task UnCloseBatchAsync(IReadOnlyCollection<Order> orders, CancellationToken cancellationToken);
}
