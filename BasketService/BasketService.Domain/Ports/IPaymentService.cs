namespace BasketService.Domain.Ports;

/// <summary>
/// Port for communicating with PaymentService to initiate payments.
/// </summary>
public interface IPaymentService
{
    /// <summary>
    /// Starts a payment transaction for an order.
    /// </summary>
    Task<StartPaymentResult> StartPaymentAsync(
        StartPaymentRequest request,
        CancellationToken cancellationToken);
}

public sealed record StartPaymentRequest(
    string OrderId,
    string? InvoiceId,
    decimal Amount,
    int Provider,
    string ReturnUrl,
    string CallbackUrl);

public sealed record StartPaymentResult(
    string PaymentId,
    string RedirectUrl,
    bool Success,
    string? ErrorMessage);
