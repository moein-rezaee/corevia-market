using InvoiceService.Application.Features.Receipts.Commands.CreateBasedOnInvoice;
using InvoiceService.Application.Features.Receipts.Commands.CreateStandalone;

namespace InvoiceService.Api.Contracts.Receipts;

public sealed class CreateStandaloneReceiptRequest
{
    public string PhoneNumber { get; init; } = string.Empty;
    public string? CustomerId { get; init; }
    public DateTime Date { get; init; }
    public string? Description { get; init; }
    public string? CurrencyId { get; init; }
    public double Discount { get; init; }
    public List<CreateReceiptDraftRequest> Drafts { get; init; } = new();

    /// <summary>
    /// Caller-supplied idempotency key. Optional for backward compatibility
    /// (no existing caller passes one today), but any caller that can retry
    /// this request (e.g. a sync pipeline re-attempting after a lost response)
    /// must supply the same key on every retry of the same logical receipt -
    /// otherwise each retry creates a separate receipt in Sepidar.
    /// </summary>
    public string? IdempotencyKey { get; init; }

    public CreateStandaloneReceiptCommand ToCommand()
        => new(
            PhoneNumber,
            CustomerId,
            Date,
            Description,
            CurrencyId,
            Discount,
            Drafts.Select(d => new CreateReceiptDraftDto(
                d.Date,
                d.Description,
                d.Number,
                d.BankAccountId,
                d.Amount
            )).ToArray(),
            IdempotencyKey);
}
