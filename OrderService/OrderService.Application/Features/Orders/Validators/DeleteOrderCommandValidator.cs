using FluentValidation;
using OrderService.Application.Features.Orders.Commands.Delete;

namespace OrderService.Application.Features.Orders.Validators;

public sealed class DeleteOrderCommandValidator : AbstractValidator<DeleteOrderCommand>
{
    public DeleteOrderCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Id is required.")
            .WithErrorCode("InvalidOrderId");
    }
}

