using FluentValidation;

namespace CatalogService.Application.Features.Items.Commands.Delete;

public sealed class DeleteItemCommandValidator : AbstractValidator<DeleteItemCommand>
{
    public DeleteItemCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
