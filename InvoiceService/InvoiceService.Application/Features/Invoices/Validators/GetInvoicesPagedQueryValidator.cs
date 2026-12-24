using FluentValidation;
using InvoiceService.Application.Features.Invoices.Queries.GetPaged;

namespace InvoiceService.Application.Features.Invoices.Validators;

public sealed class GetInvoicesPagedQueryValidator : AbstractValidator<GetInvoicesPagedQuery>
{
    public GetInvoicesPagedQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0)
            .WithMessage("Page number must be greater than 0.")
            .WithErrorCode("InvalidPageNumber");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("Page size must be between 1 and 100.")
            .WithErrorCode("InvalidPageSize");
    }
}

