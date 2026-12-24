using FluentValidation;

namespace CatalogService.Application.Features.SaleTypes.Commands.Delete;

public sealed class DeleteSaleTypeCommandValidator : AbstractValidator<DeleteSaleTypeCommand>
{
    public DeleteSaleTypeCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
