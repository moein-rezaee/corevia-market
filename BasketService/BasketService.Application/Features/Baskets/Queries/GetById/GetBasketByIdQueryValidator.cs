using FluentValidation;

namespace BasketService.Application.Features.Baskets.Queries.GetById;

public sealed class GetBasketByIdQueryValidator : AbstractValidator<GetBasketByIdQuery>
{
    public GetBasketByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Basket ID is required.");
    }
}
