using FluentValidation;

namespace CatalogService.Application.Features.Prices.Commands.Create;

public sealed class CreatePriceCommandValidator : AbstractValidator<CreatePriceCommand>
{
    public CreatePriceCommandValidator()
    {
        RuleFor(x => x.SaleTypeId).NotEmpty();
        RuleFor(x => x.ItemId).NotEmpty();
        RuleFor(x => x.CurrencyId).NotEmpty();
        RuleFor(x => x.UnitId).NotEmpty();
        RuleFor(x => x.Fee).GreaterThanOrEqualTo(0);
        RuleFor(x => x.AdditionRate).GreaterThanOrEqualTo(0);
        RuleFor(x => x.UpperMargin).GreaterThanOrEqualTo(0).When(x => x.UpperMargin.HasValue);
        RuleFor(x => x.LowerMargin).GreaterThanOrEqualTo(0).When(x => x.LowerMargin.HasValue);
    }
}
