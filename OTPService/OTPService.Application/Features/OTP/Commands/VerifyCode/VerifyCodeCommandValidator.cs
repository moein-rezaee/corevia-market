using FluentValidation;
using Microsoft.Extensions.Options;
using OTPService.Application.Features.OTP.Options;

namespace OTPService.Application.Features.OTP.Commands.VerifyCode;

public class VerifyCodeCommandValidator : AbstractValidator<VerifyCodeCommand>
{
    public VerifyCodeCommandValidator(IOptions<OtpOptions> options)
    {
        var codeLength = options.Value.CodeLength > 0 ? options.Value.CodeLength : 5;

        RuleFor(x => x.PhoneNumber)
            .NotEmpty()
            .Matches(@"^09\d{9}$")
            .WithMessage("شماره موبایل وارد شده معتبر نمی‌باشد");

        RuleFor(x => x.Code)
            .NotEmpty()
            .Length(codeLength)
            .Matches(@"^\d+$")
            .WithMessage("کد وارد شده معتبر نمی‌باشد");
    }
}
