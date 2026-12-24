using FluentValidation;
using OrderService.Application.Features.Orders.Commands.CloseBatch;

namespace OrderService.Application.Features.Orders.Validators;

public sealed class CloseOrdersBatchCommandValidator : AbstractValidator<CloseOrdersBatchCommand>
{
    public CloseOrdersBatchCommandValidator()
    {
        RuleFor(x => x.Ids)
            .NotNull()
            .Must(ids => ids.Count > 0)
            .WithMessage("Ids must not be empty.")
            .WithErrorCode("EmptyIds");

        RuleForEach(x => x.Ids)
            .Must(id => id != Guid.Empty)
            .WithMessage("Id is required.")
            .WithErrorCode("InvalidOrderId");
    }
}

