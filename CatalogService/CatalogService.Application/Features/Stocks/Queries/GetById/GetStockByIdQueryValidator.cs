using FluentValidation;

namespace CatalogService.Application.Features.Stocks.Queries.GetById;

public sealed class GetStockByIdQueryValidator : AbstractValidator<GetStockByIdQuery>
{
    public GetStockByIdQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
