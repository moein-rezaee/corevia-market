using FluentValidation;

namespace CatalogService.Application.Features.Currencies.Commands.Delete;

public sealed class DeleteCurrencyCommandValidator : AbstractValidator<DeleteCurrencyCommand>
{
    public DeleteCurrencyCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
