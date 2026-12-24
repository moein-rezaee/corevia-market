using InvoiceService.Domain.Clients;

namespace InvoiceService.Domain.Ports;

public interface IOrderToInvoiceMapper
{
    SepidarInvoiceRequestDto MapOrderToSepidarInvoice(OrderDto order);
}
