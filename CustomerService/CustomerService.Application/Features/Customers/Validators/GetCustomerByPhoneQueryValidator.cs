using CustomerService.Application.Features.Customers.Queries.GetByPhone;
using FluentValidation;

namespace CustomerService.Application.Features.Customers.Validators;

public sealed class GetCustomerByPhoneQueryValidator : AbstractValidator<GetCustomerByPhoneQuery>
{
    public GetCustomerByPhoneQueryValidator()
    {
        RuleFor(x => x.PhoneNumber)
            .NotEmpty()
            .Must(IsValidPhone).WithMessage("Phone number format is invalid.");
    }

    private static bool IsValidPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return false;
        }

        var hasLeadingPlus = phone.StartsWith('+');
        var digitCount = 0;

        for (var i = 0; i < phone.Length; i++)
        {
            var ch = phone[i];
            if (i == 0 && hasLeadingPlus)
            {
                continue;
            }

            if (!IsSupportedDigit(ch))
            {
                return false;
            }

            digitCount++;
        }

        return digitCount is >= 6 and <= 15;
    }

    private static bool IsSupportedDigit(char ch)
        => (ch >= '0' && ch <= '9') ||
           (ch >= '\u06F0' && ch <= '\u06F9') ||
           (ch >= '\u0660' && ch <= '\u0669');
}
