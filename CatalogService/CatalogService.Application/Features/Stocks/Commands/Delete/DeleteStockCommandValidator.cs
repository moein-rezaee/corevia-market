using FluentValidation;

namespace CatalogService.Application.Features.Stocks.Commands.Delete;

public sealed class DeleteStockCommandValidator : AbstractValidator<DeleteStockCommand>
{
    public DeleteStockCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
