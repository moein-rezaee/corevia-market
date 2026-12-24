using FluentValidation;

namespace CatalogService.Application.Features.Products.Queries.GetProductByCode;

public sealed class GetProductByCodeQueryValidator : AbstractValidator<GetProductByCodeQuery>
{
    public GetProductByCodeQueryValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty()
            .MaximumLength(128)
            .WithErrorCode("InvalidCode");
    }
}
