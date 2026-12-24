using ErrorHandling.Core.Exceptions;
using MediatR;
using OTPService.Domain.Interfaces;

namespace OTPService.Application.Features.OTP.Commands.VerifyCode;

public class VerifyCodeCommandHandler : IRequestHandler<VerifyCodeCommand, bool>
{
    private readonly IOtpService _otpService;

    public VerifyCodeCommandHandler(IOtpService otpService)
    {
        _otpService = otpService;
    }

    public async Task<bool> Handle(VerifyCodeCommand request, CancellationToken cancellationToken)
    {
        var isValid = await _otpService.ValidateCodeAsync(request.PhoneNumber, request.Code);
        if (!isValid)
        {
            throw new BadRequestException("Verification code is invalid.", "invalid_verification_code");
        }

        return true;
    }
}
