using CustomerService.Application.Features.Categories.Commands.Update;
using FluentValidation;

namespace CustomerService.Application.Features.Categories.Validators;

public sealed class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();

        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Code)
            .GreaterThanOrEqualTo(0);
    }
}
