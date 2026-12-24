using MediatR;

namespace InvoiceService.Application.Features.Receipts.Commands.CreateBasedOnInvoice;

public sealed record CreateReceiptBasedOnInvoiceCommand(
    string InvoiceId,
    DateTime Date,
    string? Description,
    double Discount,
    IReadOnlyCollection<CreateReceiptDraftDto> Drafts) : IRequest<ReceiptDto>;

public sealed record CreateReceiptDraftDto(
    DateTime Date,
    string? Description,
    string Number,
    string BankAccountId,
    decimal Amount);

public sealed record ReceiptDto(
    string Id,
    DateTime Date,
    string? Description,
    double Discount,
    string InvoiceId,
    IReadOnlyCollection<ReceiptDraftDto> Drafts);

public sealed record ReceiptDraftDto(
    DateTime Date,
    string? Description,
    string Number,
    string BankAccountId,
    decimal Amount);

