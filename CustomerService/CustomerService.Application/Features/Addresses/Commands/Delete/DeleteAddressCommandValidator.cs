using CustomerService.Application.Features.Addresses.Commands;
using FluentValidation;

namespace CustomerService.Application.Features.Addresses.Commands.Delete;

public sealed class DeleteAddressCommandValidator : AbstractValidator<DeleteAddressCommand>
{
    public DeleteAddressCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
