using FluentValidation;

namespace CatalogService.Application.Features.Prices.Commands.Delete;

public sealed class DeletePriceCommandValidator : AbstractValidator<DeletePriceCommand>
{
    public DeletePriceCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
