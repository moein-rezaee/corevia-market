using FluentValidation;
using OrderService.Application.Features.Orders.Commands.Create;
using OrderService.Domain.Entities;

namespace OrderService.Application.Features.Orders.Validators;

public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("UserId is required.")
            .WithErrorCode("InvalidUserId");

        RuleFor(x => x.BasketId)
            .NotEqual(Guid.Empty)
            .When(x => x.BasketId.HasValue)
            .WithMessage("BasketId must be a valid GUID when provided.")
            .WithErrorCode("InvalidBasketId");

        RuleFor(x => x)
            .Must(x =>
                !string.IsNullOrWhiteSpace(x.CustomerId)
                || !string.IsNullOrWhiteSpace(x.CustomerPhone)
                || !string.IsNullOrWhiteSpace(x.PhoneNumber)
                || !string.IsNullOrWhiteSpace(x.CustomerEmail))
            .WithMessage("Customer identity is required (CustomerId or CustomerPhone/CustomerEmail).")
            .WithErrorCode("InvalidCustomerIdentity");

        RuleFor(x => x.CurrencyId)
            .NotEmpty()
            .WithMessage("CurrencyId is required.")
            .WithErrorCode("InvalidCurrencyId");

        RuleFor(x => x.SaleTypeId)
            .NotEmpty()
            .WithMessage("SaleTypeId is required.")
            .WithErrorCode("InvalidSaleTypeId");

        RuleFor(x => x.AddressId)
            .NotEmpty()
            .When(x => x.DeliveryMethod == DeliveryMethod.CodPost)
            .WithMessage("AddressId is required for CodPost delivery.")
            .WithErrorCode("InvalidAddressId");

        RuleFor(x => x.TotalAmount)
            .GreaterThanOrEqualTo(0)
            .WithMessage("TotalAmount must be greater than or equal to zero.")
            .WithErrorCode("InvalidTotalAmount");

        RuleFor(x => x.Items)
            .NotEmpty()
            .WithMessage("Order must contain at least one item.")
            .WithErrorCode("EmptyOrderItems");

        RuleForEach(x => x.Items)
            .ChildRules(item =>
            {
                item.RuleFor(i => i.ItemId)
                    .NotEmpty()
                    .WithMessage("ItemId is required for all order items.")
                    .WithErrorCode("InvalidItemId");

                item.RuleFor(i => i.Quantity)
                    .GreaterThan(0)
                    .WithMessage("Quantity must be greater than zero.")
                    .WithErrorCode("InvalidQuantity");

                item.RuleFor(i => i.Fee)
                    .GreaterThanOrEqualTo(0)
                    .WithMessage("Fee must be greater than or equal to zero.")
                    .WithErrorCode("InvalidFee");

            });

        RuleFor(x => x)
            .Must(x => !IsInvalidCombination(x.DeliveryMethod, x.PaymentMethod))
            .WithMessage("Cannot combine CodPost delivery with PayInStore payment method.")
            .WithErrorCode("InvalidDeliveryPaymentCombination");
    }

    private static bool IsInvalidCombination(DeliveryMethod? delivery, PaymentMethod? payment)
    {
        // CodPost (پس کرایه) + PayInStore (تسویه در فروشگاه) is invalid
        return delivery == DeliveryMethod.CodPost && payment == PaymentMethod.PayInStore;
    }
}
