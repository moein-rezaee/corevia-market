using FluentValidation;

namespace InvoiceService.Application.Features.Invoices.Commands.BasedOnOrder;

public sealed class CreateInvoiceBasedOnOrderCommandValidator : AbstractValidator<CreateInvoiceBasedOnOrderCommand>
{
    public CreateInvoiceBasedOnOrderCommandValidator()
    {
        RuleFor(x => x.OrderId)
            .NotEmpty()
            .WithMessage("Order ID is required.");
    }
}
