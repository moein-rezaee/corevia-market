using FluentValidation;

namespace CatalogService.Application.Features.Prices.Queries.GetById;

public sealed class GetPriceByIdQueryValidator : AbstractValidator<GetPriceByIdQuery>
{
    public GetPriceByIdQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
