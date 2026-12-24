using CustomerService.Application.Features.Cities.Commands.Delete;
using FluentValidation;

namespace CustomerService.Application.Features.Cities.Validators;

public sealed class DeleteCityCommandValidator : AbstractValidator<DeleteCityCommand>
{
    public DeleteCityCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
