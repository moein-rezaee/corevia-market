using BasketService.Domain.Enums;
using FluentValidation;

namespace BasketService.Application.Features.Baskets.Commands.SetDeliveryMethod;

public sealed class SetDeliveryMethodCommandValidator : AbstractValidator<SetDeliveryMethodCommand>
{
    public SetDeliveryMethodCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required.");

        RuleFor(x => x.DeliveryMethod)
            .IsInEnum()
            .WithMessage("Invalid delivery method.");

    }
}
