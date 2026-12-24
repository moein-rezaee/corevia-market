using FluentValidation;
using InvoiceService.Application.Features.Receipts.Commands.CreateBasedOnInvoice;

namespace InvoiceService.Application.Features.Receipts.Validators;

public sealed class CreateReceiptBasedOnInvoiceCommandValidator : AbstractValidator<CreateReceiptBasedOnInvoiceCommand>
{
    public CreateReceiptBasedOnInvoiceCommandValidator()
    {
        RuleFor(x => x.InvoiceId)
            .NotEmpty()
            .WithMessage("InvoiceId is required.")
            .WithErrorCode("InvalidInvoiceId");

        RuleFor(x => x.Date)
            .NotEmpty()
            .WithMessage("Date is required.")
            .WithErrorCode("InvalidDate");

        RuleFor(x => x.Discount)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Discount must be greater than or equal to zero.")
            .WithErrorCode("InvalidDiscount");

        RuleFor(x => x.Drafts)
            .NotEmpty()
            .WithMessage("At least one draft is required.")
            .WithErrorCode("InvalidDrafts");

        RuleForEach(x => x.Drafts)
            .SetValidator(new CreateReceiptDraftDtoValidator());
    }
}

public sealed class CreateReceiptDraftDtoValidator : AbstractValidator<CreateReceiptDraftDto>
{
    public CreateReceiptDraftDtoValidator()
    {
        RuleFor(x => x.Date)
            .NotEmpty()
            .WithMessage("Date is required.")
            .WithErrorCode("InvalidDate");

        RuleFor(x => x.Number)
            .NotEmpty()
            .WithMessage("Number is required.")
            .WithErrorCode("InvalidNumber");

        RuleFor(x => x.BankAccountId)
            .NotEmpty()
            .WithMessage("BankAccountId is required.")
            .WithErrorCode("InvalidBankAccountId");

        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .WithMessage("Amount must be greater than zero.")
            .WithErrorCode("InvalidAmount");
    }
}

