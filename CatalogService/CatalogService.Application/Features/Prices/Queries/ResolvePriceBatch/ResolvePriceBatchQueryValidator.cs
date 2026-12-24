using FluentValidation;

namespace CatalogService.Application.Features.Prices.Queries.ResolvePriceBatch;

public sealed class ResolvePriceBatchQueryValidator : AbstractValidator<ResolvePriceBatchQuery>
{
    public ResolvePriceBatchQueryValidator()
    {
        RuleFor(x => x.Items)
            .NotNull()
            .Must(items => items.Count > 0)
            .WithMessage("Items must not be empty.")
            .WithErrorCode("EmptyItems");

        RuleForEach(x => x.Items).ChildRules(child =>
        {
            child.RuleFor(i => i.SaleTypeId)
                .NotEmpty()
                .WithErrorCode("InvalidSaleTypeId");
            child.RuleFor(i => i.ItemId)
                .NotEmpty()
                .WithErrorCode("InvalidItemId");
        });
    }
}
