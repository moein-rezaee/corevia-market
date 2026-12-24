using FluentValidation;

namespace CatalogService.Application.Features.Units.Commands.Delete;

public sealed class DeleteUnitCommandValidator : AbstractValidator<DeleteUnitCommand>
{
    public DeleteUnitCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
