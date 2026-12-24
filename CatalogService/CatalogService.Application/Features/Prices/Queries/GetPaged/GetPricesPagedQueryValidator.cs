using System;
using CatalogService.Application.Common.Sorting;
using CatalogService.Domain.Entities;
using FluentValidation;

namespace CatalogService.Application.Features.Prices.Queries.GetPaged;

public sealed class GetPricesPagedQueryValidator : AbstractValidator<GetPricesPagedQuery>
{
    public GetPricesPagedQueryValidator()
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

        RuleFor(x => x.SaleTypeId)
            .Must(BeGuid)
            .WithMessage("saleTypeId must be a valid GUID.")
            .WithErrorCode("InvalidIdentifier")
            .When(x => !string.IsNullOrWhiteSpace(x.SaleTypeId));

        RuleFor(x => x.ItemId)
            .Must(BeGuid)
            .WithMessage("itemId must be a valid GUID.")
            .WithErrorCode("InvalidIdentifier")
            .When(x => !string.IsNullOrWhiteSpace(x.ItemId));
    }

    private static bool BeGuid(string value) => Guid.TryParse(value, out _);
}
