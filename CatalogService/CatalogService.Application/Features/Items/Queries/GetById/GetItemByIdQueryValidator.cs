using FluentValidation;

namespace CatalogService.Application.Features.Items.Queries.GetById;

public sealed class GetItemByIdQueryValidator : AbstractValidator<GetItemByIdQuery>
{
    public GetItemByIdQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
