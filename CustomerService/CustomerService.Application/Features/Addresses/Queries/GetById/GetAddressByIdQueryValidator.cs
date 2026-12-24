using CustomerService.Application.Features.Addresses.Queries;
using FluentValidation;

namespace CustomerService.Application.Features.Addresses.Queries.GetById;

public sealed class GetAddressByIdQueryValidator : AbstractValidator<GetAddressByIdQuery>
{
    public GetAddressByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
