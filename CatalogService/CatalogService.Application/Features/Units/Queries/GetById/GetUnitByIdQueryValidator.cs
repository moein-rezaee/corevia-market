using FluentValidation;

namespace CatalogService.Application.Features.Units.Queries.GetById;

public sealed class GetUnitByIdQueryValidator : AbstractValidator<GetUnitByIdQuery>
{
    public GetUnitByIdQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
