using CatalogService.Application.Common.Sorting;
using CatalogService.Domain.Entities;
using FluentValidation;

namespace CatalogService.Application.Features.Items.Queries.GetPaged;

public sealed class GetItemsPagedQueryValidator : AbstractValidator<GetItemsPagedQuery>
{
    public GetItemsPagedQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0)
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

        RuleFor(x => x.Barcode)
            .MaximumLength(100)
            .WithMessage("barcode cannot exceed 100 characters.")
            .WithErrorCode("InvalidBarcode")
            .When(x => !string.IsNullOrWhiteSpace(x.Barcode));
    }
}
