using CustomerService.Application.Features.LegalCustomers.Queries.GetById;
using FluentValidation;

namespace CustomerService.Application.Features.LegalCustomers.Validators;

public sealed class GetLegalCustomerByIdQueryValidator : AbstractValidator<GetLegalCustomerByIdQuery>
{
    public GetLegalCustomerByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
