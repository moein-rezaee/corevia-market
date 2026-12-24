namespace InvoiceService.Domain.Clients;

public sealed record PosInvoicePaymentStartResult(
    bool Accepted,
    string? RequestId,
    string? Message);
