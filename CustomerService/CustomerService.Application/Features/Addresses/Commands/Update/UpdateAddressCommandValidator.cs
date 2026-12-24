using CustomerService.Application.Features.Addresses.Commands;
using FluentValidation;

namespace CustomerService.Application.Features.Addresses.Commands.Update;

public sealed class UpdateAddressCommandValidator : AbstractValidator<UpdateAddressCommand>
{
    public UpdateAddressCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
        RuleFor(x => x.CustomerId)
            .NotEmpty();

        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(128);

        RuleFor(x => x.Address)
            .NotEmpty()
            .MaximumLength(512);

        RuleFor(x => x.CityId)
            .NotEmpty();
    
        RuleFor(x => x.PostalCode)
            .Matches(@"^[0-9]{5,10}$").WithMessage("Postal code must contain 5 to 10 digits.")
            .When(x => !string.IsNullOrWhiteSpace(x.PostalCode));

        RuleFor(x => x.Description)
            .MaximumLength(512)
            .When(x => !string.IsNullOrWhiteSpace(x.Description));
    }
}
