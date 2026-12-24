using BasketService.Domain.Enums;
using FluentValidation;

namespace BasketService.Application.Features.Baskets.Commands.Checkout;

public sealed class CheckoutBasketCommandValidator : AbstractValidator<CheckoutBasketCommand>
{
    public CheckoutBasketCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required.");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty()
            .WithMessage("Phone number is required.");

        RuleFor(x => x.DeliveryMethod)
            .IsInEnum()
            .WithMessage("Delivery method must be a valid value.");

        RuleFor(x => x.PaymentMethod)
            .IsInEnum()
            .WithMessage("Payment method must be a valid value.");

        RuleFor(x => x)
            .Must(x => !(x.DeliveryMethod == (int)DeliveryMethodType.CodPost && x.PaymentMethod == (int)Domain.Entities.PaymentMethod.PayInStore))
            .WithMessage("Cannot use PayInStore payment method with CodPost delivery.");

        RuleFor(x => x.ReturnUrl)
            .NotEmpty()
            .WithMessage("Return URL is required.")
            .MaximumLength(2000)
            .WithMessage("Return URL cannot exceed 2000 characters.")
            .Must(uri => Uri.TryCreate(uri, UriKind.Absolute, out _))
            .WithMessage("Return URL must be a valid absolute URL.");

        RuleFor(x => x.CallbackUrl)
            .NotEmpty()
            .WithMessage("Callback URL is required.")
            .MaximumLength(2000)
            .WithMessage("Callback URL cannot exceed 2000 characters.")
            .Must(uri => Uri.TryCreate(uri, UriKind.Absolute, out _))
            .WithMessage("Callback URL must be a valid absolute URL.");
    }
}
