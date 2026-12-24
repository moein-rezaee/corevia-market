using CustomerService.Application.Features.Provinces.Commands.Delete;
using FluentValidation;

namespace CustomerService.Application.Features.Provinces.Validators;

public sealed class DeleteProvinceCommandValidator : AbstractValidator<DeleteProvinceCommand>
{
    public DeleteProvinceCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
