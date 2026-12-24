using BasketService.Application.Features.Baskets.Dtos;
using MediatR;

namespace BasketService.Application.Features.Baskets.Commands.Checkout;

public sealed record CheckoutBasketCommand(
    string UserId,
    string? PhoneNumber,
    int DeliveryMethod,
    int PaymentMethod,
    string ReturnUrl,
    string CallbackUrl) : IRequest<BasketCheckoutResultDto>;
