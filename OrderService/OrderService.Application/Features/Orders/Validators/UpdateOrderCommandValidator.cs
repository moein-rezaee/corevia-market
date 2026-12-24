using FluentValidation;
using OrderService.Application.Features.Orders.Commands.Update;
using OrderService.Domain.Entities;

namespace OrderService.Application.Features.Orders.Validators;

public sealed class UpdateOrderCommandValidator : AbstractValidator<UpdateOrderCommand>
{
    public UpdateOrderCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Id is required.")
            .WithErrorCode("InvalidOrderId");

        RuleFor(x => x.TotalAmount)
            .GreaterThanOrEqualTo(0)
            .When(x => x.TotalAmount.HasValue)
            .WithMessage("TotalAmount must be greater than or equal to zero.")
            .WithErrorCode("InvalidTotalAmount");

        RuleFor(x => x)
            .Must(cmd =>
                !string.IsNullOrWhiteSpace(cmd.AddressId) ||
                cmd.DeliveryMethod.HasValue ||
                cmd.PaymentMethod.HasValue ||
                cmd.Status.HasValue ||
                cmd.TotalAmount.HasValue)
            .WithMessage("At least one field must be provided.")
            .WithErrorCode("NoFieldsToUpdate");

        RuleFor(x => x)
            .Must(x => !IsInvalidCombination(x.DeliveryMethod, x.PaymentMethod))
            .When(x => x.DeliveryMethod.HasValue || x.PaymentMethod.HasValue)
            .WithMessage("Cannot combine CodPost delivery with PayInStore payment method.")
            .WithErrorCode("InvalidDeliveryPaymentCombination");
    }

    private static bool IsInvalidCombination(DeliveryMethod? delivery, PaymentMethod? payment)
    {
        // CodPost (پس کرایه) + PayInStore (تسویه در فروشگاه) is invalid
        return delivery == DeliveryMethod.CodPost && payment == PaymentMethod.PayInStore;
    }
}

