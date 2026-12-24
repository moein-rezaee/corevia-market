using FluentValidation;
using OrderService.Application.Features.Orders.Commands.CreateWalletTopUp;

namespace OrderService.Application.Features.Orders.Validators;

public sealed class CreateWalletTopUpOrderCommandValidator : AbstractValidator<CreateWalletTopUpOrderCommand>
{
    private const decimal MinAmount = 1000;
    private const decimal MaxAmount = 500_000_000_000;

    public CreateWalletTopUpOrderCommandValidator()
    {
        RuleFor(x => x.TopUpIntentId)
            .NotEqual(Guid.Empty)
            .WithMessage("TopUpIntentId is required.")
            .WithErrorCode("InvalidTopUpIntentId");

        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("UserId is required.")
            .WithErrorCode("InvalidUserId");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty()
            .WithMessage("PhoneNumber is required.")
            .WithErrorCode("PhoneNumberRequired");

        RuleFor(x => x.Amount)
            .GreaterThanOrEqualTo(MinAmount)
            .WithMessage($"Amount must be at least {MinAmount} Rials.")
            .WithErrorCode("AmountTooSmall")
            .LessThanOrEqualTo(MaxAmount)
            .WithMessage($"Amount cannot exceed {MaxAmount} Rials.")
            .WithErrorCode("AmountTooLarge");
    }
}
