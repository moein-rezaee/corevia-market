using FluentValidation;
using OrderService.Application.Features.Orders.Queries.GetPaged;

namespace OrderService.Application.Features.Orders.Validators;

public sealed class GetOrdersPagedQueryValidator : AbstractValidator<GetOrdersPagedQuery>
{
    public GetOrdersPagedQueryValidator()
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

