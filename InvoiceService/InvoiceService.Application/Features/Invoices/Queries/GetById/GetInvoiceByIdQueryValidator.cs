using FluentValidation;

namespace InvoiceService.Application.Features.Invoices.Queries.GetById;

public sealed class GetInvoiceByIdQueryValidator : AbstractValidator<GetInvoiceByIdQuery>
{
    public GetInvoiceByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Invoice ID is required.");
    }
}
