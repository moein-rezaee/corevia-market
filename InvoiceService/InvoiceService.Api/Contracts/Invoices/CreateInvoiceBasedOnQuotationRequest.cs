using InvoiceService.Application.Features.Invoices.Commands.BasedOnQuotation;

namespace InvoiceService.Api.Contracts.Invoices;

public sealed class CreateInvoiceBasedOnQuotationRequest
{
    public string QuotationId { get; init; } = string.Empty;

    public CreateInvoiceBasedOnQuotationCommand ToCommand()
        => new(QuotationId);
}

