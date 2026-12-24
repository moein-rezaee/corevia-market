using FluentValidation;

namespace CatalogService.Application.Features.Products.Queries.GetProductsPaged;

public sealed class GetProductsPagedQueryValidator : AbstractValidator<GetProductsPagedQuery>
{
    public GetProductsPagedQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Page number must be greater than 0.")
            .WithErrorCode("InvalidPageNumber");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("Page size must be between 1 and 100.")
            .WithErrorCode("InvalidPageSize");

        RuleFor(x => x.SortBy)
            .IsInEnum()
            .WithMessage("sortBy is invalid.")
            .WithErrorCode("InvalidSortField");

        RuleFor(x => x.SortDirection)
            .IsInEnum()
            .WithMessage("sortDirection is invalid.")
            .WithErrorCode("InvalidSortDirection");

        RuleFor(x => x.Title)
            .MaximumLength(200)
            .WithMessage("title cannot exceed 200 characters.")
            .WithErrorCode("InvalidTitle")
            .When(x => !string.IsNullOrWhiteSpace(x.Title));

        RuleFor(x => x.Code)
            .MaximumLength(100)
            .WithMessage("code cannot exceed 100 characters.")
            .WithErrorCode("InvalidCode")
            .When(x => !string.IsNullOrWhiteSpace(x.Code));

        RuleFor(x => x.MinPrice)
            .GreaterThanOrEqualTo(0)
            .When(x => x.MinPrice.HasValue)
            .WithMessage("minPrice must be greater than or equal to 0.")
            .WithErrorCode("InvalidMinPrice");

        RuleFor(x => x.MaxPrice)
            .GreaterThanOrEqualTo(0)
            .When(x => x.MaxPrice.HasValue)
            .WithMessage("maxPrice must be greater than or equal to 0.")
            .WithErrorCode("InvalidMaxPrice");

        RuleFor(x => x)
            .Must(x => !x.MinPrice.HasValue || !x.MaxPrice.HasValue || x.MinPrice <= x.MaxPrice)
            .WithMessage("minPrice must be less than or equal to maxPrice.")
            .WithErrorCode("InvalidRange");
    }
}
