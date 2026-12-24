using FluentValidation;

namespace CatalogService.Application.Features.SaleTypes.Queries.GetById;

public sealed class GetSaleTypeByIdQueryValidator : AbstractValidator<GetSaleTypeByIdQuery>
{
    public GetSaleTypeByIdQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
