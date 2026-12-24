using FluentValidation;

namespace BasketService.Application.Features.Baskets.Commands.SetAddress;

public sealed class SetAddressCommandValidator : AbstractValidator<SetAddressCommand>
{
    public SetAddressCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required.");

        RuleFor(x => x.AddressId)
            .NotEmpty()
            .WithMessage("Address ID is required.");
    }
}
