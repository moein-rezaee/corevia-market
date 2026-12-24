using InvoiceService.Application.Features.Receipts.Commands.CreateBasedOnInvoice;

namespace InvoiceService.Api.Contracts.Receipts;

public sealed class CreateReceiptBasedOnInvoiceRequest
{
    public string InvoiceId { get; init; } = string.Empty;
    public DateTime Date { get; init; }
    public string? Description { get; init; }
    public double Discount { get; init; }
    public List<CreateReceiptDraftRequest> Drafts { get; init; } = new();

    public CreateReceiptBasedOnInvoiceCommand ToCommand()
        => new(
            InvoiceId,
            Date,
            Description,
            Discount,
            Drafts.Select(d => new CreateReceiptDraftDto(
                d.Date,
                d.Description,
                d.Number,
                d.BankAccountId,
                d.Amount
            )).ToArray());
}

public sealed class CreateReceiptDraftRequest
{
    public DateTime Date { get; init; }
    public string? Description { get; init; }
    public string Number { get; init; } = string.Empty;
    public string BankAccountId { get; init; } = string.Empty;
    public decimal Amount { get; init; }
}

