using FluentValidation;
using OrderService.Application.Features.Orders.Commands.Close;

namespace OrderService.Application.Features.Orders.Validators;

public sealed class CloseOrderCommandValidator : AbstractValidator<CloseOrderCommand>
{
    public CloseOrderCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Id is required.")
            .WithErrorCode("InvalidOrderId");
    }
}

