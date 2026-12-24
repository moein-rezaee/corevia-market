namespace InvoiceService.Application.Features.Invoices.Dtos;

public sealed record CreateInvoiceItemDto(
    string ItemId,
    string? StockId,
    string? TracingId,
    double Quantity,
    double? SecondaryQuantity,
    double Fee,
    double Price,
    double Discount,
    double? Tax,
    double? Duty,
    double? Addition,
    double NetPrice);
