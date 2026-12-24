using FluentValidation;

namespace BasketService.Application.Features.Baskets.Commands.MergeGuestBasket;

public sealed class MergeGuestBasketCommandValidator : AbstractValidator<MergeGuestBasketCommand>
{
    public MergeGuestBasketCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("UserId is required.");

        RuleFor(x => x.GuestBasketItems)
            .NotNull().WithMessage("GuestBasketItems cannot be null.");

        RuleForEach(x => x.GuestBasketItems).ChildRules(item =>
        {
            item.RuleFor(x => x.ItemId)
                .NotEmpty().WithMessage("ItemId is required.");

            item.RuleFor(x => x.Quantity)
                .GreaterThan(0).WithMessage("Quantity must be greater than zero.");
        });
    }
}
