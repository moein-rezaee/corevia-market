namespace InvoiceService.Application.Features.Invoices.Dtos;

public sealed record PurchaseAnalysisDto(
    string ItemId,
    string ItemTitle,
    string? ItemCode,
    decimal PurchasedPrice,
    decimal CurrentPrice,
    decimal PriceChangeAmount,
    decimal PriceChangePercent,
    DateTimeOffset PurchasedDate,
    string InvoiceId);
