using FluentValidation;

namespace CatalogService.Application.Features.SaleTypes.Commands.Update;

public sealed class UpdateSaleTypeCommandValidator : AbstractValidator<UpdateSaleTypeCommand>
{
    public UpdateSaleTypeCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Market).IsInEnum();
    }
}
