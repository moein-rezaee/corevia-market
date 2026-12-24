using CustomerService.Application.Features.Phones.Queries.GetById;
using FluentValidation;

namespace CustomerService.Application.Features.Phones.Validators;

public sealed class GetPhoneByIdQueryValidator : AbstractValidator<GetPhoneByIdQuery>
{
    public GetPhoneByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
