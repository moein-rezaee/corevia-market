using FluentValidation;

namespace CatalogService.Application.Features.Currencies.Commands.Update;

public sealed class UpdateCurrencyCommandValidator : AbstractValidator<UpdateCurrencyCommand>
{
    public UpdateCurrencyCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PrecisionCount).GreaterThanOrEqualTo(0);
    }
}
