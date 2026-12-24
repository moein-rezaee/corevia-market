using InvoiceService.Application.Features.Receipts.Commands.CreateBasedOnInvoice;
using MediatR;

namespace InvoiceService.Application.Features.Receipts.Commands.CreateStandalone;

public sealed record CreateStandaloneReceiptCommand(
    string PhoneNumber,
    string? CustomerId,
    DateTime Date,
    string? Description,
    string? CurrencyId,
    double Discount,
    IReadOnlyCollection<CreateReceiptDraftDto> Drafts,
    string? IdempotencyKey = null) : IRequest<ReceiptDto>;
