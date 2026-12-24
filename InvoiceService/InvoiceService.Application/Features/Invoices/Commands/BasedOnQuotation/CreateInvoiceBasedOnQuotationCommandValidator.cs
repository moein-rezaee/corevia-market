using FluentValidation;

namespace InvoiceService.Application.Features.Invoices.Commands.BasedOnQuotation;

public sealed class CreateInvoiceBasedOnQuotationCommandValidator : AbstractValidator<CreateInvoiceBasedOnQuotationCommand>
{
    public CreateInvoiceBasedOnQuotationCommandValidator()
    {
        RuleFor(x => x.QuotationId)
            .NotEmpty()
            .WithMessage("Quotation ID is required.");
    }
}
