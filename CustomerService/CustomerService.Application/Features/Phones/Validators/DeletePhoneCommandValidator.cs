using CustomerService.Application.Features.Phones.Commands.Delete;
using FluentValidation;

namespace CustomerService.Application.Features.Phones.Validators;

public sealed class DeletePhoneCommandValidator : AbstractValidator<DeletePhoneCommand>
{
    public DeletePhoneCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
