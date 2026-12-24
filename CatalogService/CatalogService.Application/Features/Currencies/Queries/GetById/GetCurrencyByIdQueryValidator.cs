using FluentValidation;

namespace CatalogService.Application.Features.Currencies.Queries.GetById;

public sealed class GetCurrencyByIdQueryValidator : AbstractValidator<GetCurrencyByIdQuery>
{
    public GetCurrencyByIdQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
