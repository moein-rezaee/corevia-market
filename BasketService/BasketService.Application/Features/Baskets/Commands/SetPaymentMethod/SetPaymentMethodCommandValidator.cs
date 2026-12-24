using BasketService.Domain.Entities;
using FluentValidation;

namespace BasketService.Application.Features.Baskets.Commands.SetPaymentMethod;

public sealed class SetPaymentMethodCommandValidator : AbstractValidator<SetPaymentMethodCommand>
{
    public SetPaymentMethodCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required.");

        RuleFor(x => x.PaymentMethod)
            .IsInEnum()
            .WithMessage("Payment method must be a valid value.");

    }
}
