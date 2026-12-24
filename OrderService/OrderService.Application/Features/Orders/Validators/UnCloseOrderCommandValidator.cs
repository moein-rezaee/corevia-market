using FluentValidation;
using OrderService.Application.Features.Orders.Commands.UnClose;

namespace OrderService.Application.Features.Orders.Validators;

public sealed class UnCloseOrderCommandValidator : AbstractValidator<UnCloseOrderCommand>
{
    public UnCloseOrderCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Id is required.")
            .WithErrorCode("InvalidOrderId");
    }
}

