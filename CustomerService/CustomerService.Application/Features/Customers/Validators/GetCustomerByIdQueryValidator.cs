using CustomerService.Application.Features.Customers.Queries.GetById;
using FluentValidation;

namespace CustomerService.Application.Features.Customers.Validators;

public sealed class GetCustomerByIdQueryValidator : AbstractValidator<GetCustomerByIdQuery>
{
    public GetCustomerByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
