using CustomerService.Application.Features.RealCustomers.Commands.Delete;
using FluentValidation;

namespace CustomerService.Application.Features.RealCustomers.Validators;

public sealed class DeleteRealCustomerCommandValidator : AbstractValidator<DeleteRealCustomerCommand>
{
    public DeleteRealCustomerCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
