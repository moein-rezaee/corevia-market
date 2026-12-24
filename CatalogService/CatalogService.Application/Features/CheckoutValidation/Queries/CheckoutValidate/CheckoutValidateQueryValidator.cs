using FluentValidation;

namespace CatalogService.Application.Features.CheckoutValidation.Queries.CheckoutValidate;

public sealed class CheckoutValidateQueryValidator : AbstractValidator<CheckoutValidateQuery>
{
    public CheckoutValidateQueryValidator()
    {
        RuleFor(x => x.Items)
            .NotEmpty()
            .WithMessage("Items list cannot be empty.");

        RuleForEach(x => x.Items)
            .ChildRules(item =>
            {
                item.RuleFor(x => x.ItemId)
                    .NotEmpty()
                    .WithMessage("Item ID is required.");

                item.RuleFor(x => x.RequestedQty)
                    .GreaterThan(0)
                    .WithMessage("Requested quantity must be greater than 0.");
            });
    }
}
