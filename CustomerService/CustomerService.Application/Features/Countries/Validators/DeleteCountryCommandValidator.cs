using CustomerService.Application.Features.Countries.Commands.Delete;
using FluentValidation;

namespace CustomerService.Application.Features.Countries.Validators;

public sealed class DeleteCountryCommandValidator : AbstractValidator<DeleteCountryCommand>
{
    public DeleteCountryCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
