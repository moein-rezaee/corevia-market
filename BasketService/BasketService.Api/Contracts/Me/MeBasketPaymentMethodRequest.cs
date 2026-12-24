using BasketService.Domain.Entities;

namespace BasketService.Api.Contracts.Me;

public sealed class MeBasketPaymentMethodRequest
{
    public PaymentMethod PaymentMethod { get; init; }
}

