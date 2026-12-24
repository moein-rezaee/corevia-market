using InvoiceService.Domain.Clients;

namespace InvoiceService.Domain.Ports;

/// <summary>
/// کلاینت برای فراخوانی OrderService و دریافت اطلاعات Order
/// </summary>
public interface IOrderServiceClient
{
    /// <summary>
    /// دریافت Order کامل با تمام Items از OrderService
    /// </summary>
    Task<OrderDto?> GetOrderByIdAsync(string orderId, CancellationToken cancellationToken = default);
}
