using FluentValidation;

namespace BasketService.Application.Features.Baskets.Commands.AddItem;

public sealed class AddBasketItemCommandValidator : AbstractValidator<AddBasketItemCommand>
{
    public AddBasketItemCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.ItemId).NotEmpty();
        // Set-Quantity semantics: 0 means remove.
        RuleFor(x => x.Quantity).GreaterThanOrEqualTo(0);
    }
}
