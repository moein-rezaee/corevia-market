using FluentValidation;

namespace CatalogService.Application.Features.Stocks.Queries.CheckAvailabilityBatch;

public sealed class CheckAvailabilityBatchQueryValidator : AbstractValidator<CheckAvailabilityBatchQuery>
{
    public CheckAvailabilityBatchQueryValidator()
    {
        RuleFor(x => x.Items)
            .NotNull()
            .Must(items => items.Count > 0)
            .WithMessage("Items must not be empty.")
            .WithErrorCode("EmptyItems");

        RuleForEach(x => x.Items).ChildRules(child =>
        {
            child.RuleFor(i => i.ItemId)
                .NotEmpty()
                .WithErrorCode("InvalidItemId");
            child.RuleFor(i => i.Quantity)
                .GreaterThan(0)
                .WithErrorCode("InvalidQuantity");
        });
    }
}
