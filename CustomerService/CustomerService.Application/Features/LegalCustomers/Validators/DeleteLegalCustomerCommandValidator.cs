using CustomerService.Application.Features.LegalCustomers.Commands.Delete;
using FluentValidation;

namespace CustomerService.Application.Features.LegalCustomers.Validators;

public sealed class DeleteLegalCustomerCommandValidator : AbstractValidator<DeleteLegalCustomerCommand>
{
    public DeleteLegalCustomerCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
