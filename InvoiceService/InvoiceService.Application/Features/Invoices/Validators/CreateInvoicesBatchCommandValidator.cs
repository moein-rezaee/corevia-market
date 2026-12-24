using FluentValidation;
using InvoiceService.Application.Features.Invoices.Commands.CreateBatch;

namespace InvoiceService.Application.Features.Invoices.Validators;

public sealed class CreateInvoicesBatchCommandValidator : AbstractValidator<CreateInvoicesBatchCommand>
{
    public CreateInvoicesBatchCommandValidator()
    {
        RuleFor(x => x.Invoices)
            .NotEmpty()
            .WithMessage("At least one invoice is required.")
            .WithErrorCode("InvalidInvoices");

        RuleForEach(x => x.Invoices)
            .SetValidator(new CreateInvoiceCommandValidator());
    }
}
