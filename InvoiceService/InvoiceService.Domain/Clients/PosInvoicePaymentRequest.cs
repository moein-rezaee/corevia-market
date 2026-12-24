namespace InvoiceService.Domain.Clients;

public sealed record PosInvoicePaymentRequest(
    string RequestId,
    string InvoiceId,
    int? InvoiceNumber,
    string? CustomerId,
    decimal Amount,
    string Description,
    DateTime? InvoiceDate,
    string PosDeviceCode,
    int PaymentGatewayRef = 1);

public sealed record PendingPosInvoicePayment(
    string CallbackToken,
    string RequestId,
    string InvoiceId,
    int? InvoiceNumber,
    decimal Amount,
    DateTime CreatedAtUtc,
    bool Completed = false);
