using FluentValidation;

namespace CatalogService.Application.Features.Stocks.Commands.Create;

public sealed class CreateStockCommandValidator : AbstractValidator<CreateStockCommand>
{
    public CreateStockCommandValidator()
    {
        RuleFor(x => x.Code).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
    }
}
