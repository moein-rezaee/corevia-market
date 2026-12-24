using CatalogService.Domain.Entities;
using FluentValidation;

namespace CatalogService.Application.Features.Items.Commands.Create;

public sealed class CreateItemCommandValidator : AbstractValidator<CreateItemCommand>
{
    public CreateItemCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Barcode).MaximumLength(128);
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.UnitsRatio).GreaterThan(0).When(x => x.UnitsRatio.HasValue);
        RuleFor(x => x.Weight).GreaterThanOrEqualTo(0).When(x => x.Weight.HasValue);
        RuleFor(x => x.Volume).GreaterThanOrEqualTo(0).When(x => x.Volume.HasValue);
        RuleFor(x => x.ConsumerFee).GreaterThanOrEqualTo(0).When(x => x.ConsumerFee.HasValue);
        RuleFor(x => x.TaxRate).InclusiveBetween(0, 100).When(x => x.TaxRate.HasValue);
        RuleFor(x => x.DutyRate).InclusiveBetween(0, 100).When(x => x.DutyRate.HasValue);
    }
}
