using FluentValidation;

namespace CatalogService.Application.Features.SaleTypes.Commands.Create;

public sealed class CreateSaleTypeCommandValidator : AbstractValidator<CreateSaleTypeCommand>
{
    public CreateSaleTypeCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Market)
            .IsInEnum();
    }
}
