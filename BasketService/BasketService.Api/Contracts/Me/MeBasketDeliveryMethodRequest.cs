using BasketService.Domain.Enums;

namespace BasketService.Api.Contracts.Me;

public sealed class MeBasketDeliveryMethodRequest
{
    public DeliveryMethodType DeliveryMethod { get; init; }
}

