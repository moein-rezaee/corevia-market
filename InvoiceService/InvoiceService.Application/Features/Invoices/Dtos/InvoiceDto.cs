namespace InvoiceService.Application.Features.Invoices.Dtos;

public sealed record InvoiceDto(
    string Id,
    int? Number,
    DateTime? Date,
    string? QuotationId,
    string? OrderId,
    string? CustomerId,
    string? CurrencyId,
    double? Rate,
    string? SaleTypeId,
    string? AddressId,
    double? Price,
    double? Tax,
    double? Duty,
    double? Discount,
    double? Addition,
    double? NetPrice,
    bool IsPaid,
    int StatusCode,
    IReadOnlyCollection<InvoiceItemDto> Items);

public sealed record InvoiceItemDto(
    string Id,
    string? ItemId,
    string? ItemTitle,
    string? TracingId,
    string? StockId,
    double Quantity,
    double? SecondaryQuantity,
    double Fee,
    double Price,
    double Discount,
    double? Tax,
    double? Duty,
    double? Addition,
    double NetPrice);

