using CustomerService.Application.Features.Categories.Commands.Create;
using FluentValidation;

namespace CustomerService.Application.Features.Categories.Validators;

public sealed class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Code)
            .GreaterThanOrEqualTo(0);
    }
}
