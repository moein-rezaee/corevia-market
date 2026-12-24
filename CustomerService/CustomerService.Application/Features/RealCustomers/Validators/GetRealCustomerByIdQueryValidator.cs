using CustomerService.Application.Features.RealCustomers.Queries.GetById;
using FluentValidation;

namespace CustomerService.Application.Features.RealCustomers.Validators;

public sealed class GetRealCustomerByIdQueryValidator : AbstractValidator<GetRealCustomerByIdQuery>
{
    public GetRealCustomerByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
