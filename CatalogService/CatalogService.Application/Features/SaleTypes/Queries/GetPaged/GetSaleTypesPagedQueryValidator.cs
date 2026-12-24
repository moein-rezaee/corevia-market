using FluentValidation;

namespace CatalogService.Application.Features.SaleTypes.Queries.GetPaged;

public sealed class GetSaleTypesPagedQueryValidator : AbstractValidator<GetSaleTypesPagedQuery>
{
    public GetSaleTypesPagedQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0)
            .WithMessage("Page number must be greater than 0.")
            .WithErrorCode("InvalidPageNumber");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("Page size must be between 1 and 100.")
            .WithErrorCode("InvalidPageSize");
    }
}
