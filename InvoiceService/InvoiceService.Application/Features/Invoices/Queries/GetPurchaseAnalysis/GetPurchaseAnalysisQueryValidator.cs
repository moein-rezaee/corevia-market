using FluentValidation;

namespace InvoiceService.Application.Features.Invoices.Queries.GetPurchaseAnalysis;

public sealed class GetPurchaseAnalysisQueryValidator : AbstractValidator<GetPurchaseAnalysisQuery>
{
    public GetPurchaseAnalysisQueryValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty()
            .WithErrorCode("InvalidCustomerId")
            .WithMessage("شناسه مشتری نمی‌تواند خالی باشد");

        RuleFor(x => x.Timeframe)
            .IsInEnum()
            .WithErrorCode("InvalidTimeframe")
            .WithMessage("بازه زمانی نامعتبر است");

        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1)
            .WithErrorCode("InvalidPageNumber")
            .WithMessage("شماره صفحه باید بزرگتر یا مساوی ۱ باشد");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithErrorCode("InvalidPageSize")
            .WithMessage("اندازه صفحه باید بین ۱ تا ۱۰۰ باشد");
    }
}
