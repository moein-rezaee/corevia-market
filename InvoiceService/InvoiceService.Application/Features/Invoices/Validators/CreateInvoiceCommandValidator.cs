using FluentValidation;
using InvoiceService.Application.Features.Invoices.Commands.Create;
using InvoiceService.Application.Features.Invoices.Dtos;

namespace InvoiceService.Application.Features.Invoices.Validators;

public sealed class CreateInvoiceCommandValidator : AbstractValidator<CreateInvoiceCommand>
{
    public CreateInvoiceCommandValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty()
            .WithMessage("CustomerId is required.")
            .WithErrorCode("InvalidCustomerId");

        RuleFor(x => x.CurrencyId)
            .NotEmpty()
            .WithMessage("CurrencyId is required.")
            .WithErrorCode("InvalidCurrencyId");

        RuleFor(x => x.SaleTypeId)
            .NotEmpty()
            .WithMessage("SaleTypeId is required.")
            .WithErrorCode("InvalidSaleTypeId");

        RuleFor(x => x.Price)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Price must be greater than or equal to zero.")
            .WithErrorCode("InvalidPrice");

        RuleFor(x => x.Discount)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Discount must be greater than or equal to zero.")
            .WithErrorCode("InvalidDiscount");

        RuleFor(x => x.NetPrice)
            .GreaterThanOrEqualTo(0)
            .WithMessage("NetPrice must be greater than or equal to zero.")
            .WithErrorCode("InvalidNetPrice");

        RuleFor(x => x.Items)
            .NotEmpty()
            .WithMessage("At least one item is required.")
            .WithErrorCode("InvalidItems");

        RuleForEach(x => x.Items)
            .SetValidator(new CreateInvoiceItemDtoValidator());
    }
}

public sealed class CreateInvoiceItemDtoValidator : AbstractValidator<CreateInvoiceItemDto>
{
    public CreateInvoiceItemDtoValidator()
    {
        RuleFor(x => x.ItemId)
            .NotEmpty()
            .WithMessage("ItemId is required.")
            .WithErrorCode("InvalidItemId");

        RuleFor(x => x.Quantity)
            .GreaterThan(0)
            .WithMessage("Quantity must be greater than zero.")
            .WithErrorCode("InvalidQuantity");

        RuleFor(x => x.Fee)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Fee must be greater than or equal to zero.")
            .WithErrorCode("InvalidFee");

        RuleFor(x => x.Price)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Price must be greater than or equal to zero.")
            .WithErrorCode("InvalidPrice");

        RuleFor(x => x.Discount)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Discount must be greater than or equal to zero.")
            .WithErrorCode("InvalidDiscount");

        RuleFor(x => x.NetPrice)
            .GreaterThanOrEqualTo(0)
            .WithMessage("NetPrice must be greater than or equal to zero.")
            .WithErrorCode("InvalidNetPrice");
    }
}

