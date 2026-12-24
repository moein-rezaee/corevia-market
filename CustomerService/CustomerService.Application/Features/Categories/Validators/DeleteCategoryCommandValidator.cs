using CustomerService.Application.Features.Categories.Commands.Delete;
using FluentValidation;

namespace CustomerService.Application.Features.Categories.Validators;

public sealed class DeleteCategoryCommandValidator : AbstractValidator<DeleteCategoryCommand>
{
    public DeleteCategoryCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
