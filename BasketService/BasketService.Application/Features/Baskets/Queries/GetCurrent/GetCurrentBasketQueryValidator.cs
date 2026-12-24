using FluentValidation;

namespace BasketService.Application.Features.Baskets.Queries.GetCurrent;

public sealed class GetCurrentBasketQueryValidator : AbstractValidator<GetCurrentBasketQuery>
{
    public GetCurrentBasketQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required.");
    }
}
