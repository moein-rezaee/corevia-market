using FluentValidation;

namespace CatalogService.Application.Features.Currencies.Commands.Create;

public sealed class CreateCurrencyCommandValidator : AbstractValidator<CreateCurrencyCommand>
{
    public CreateCurrencyCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PrecisionCount).GreaterThanOrEqualTo(0);
    }
}
