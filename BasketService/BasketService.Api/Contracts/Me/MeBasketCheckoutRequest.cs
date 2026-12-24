namespace BasketService.Api.Contracts.Me;

public sealed class MeBasketCheckoutRequest
{
    public int DeliveryMethod { get; init; }
    public int PaymentMethod { get; init; }
    public required string ReturnUrl { get; init; }
    public required string CallbackUrl { get; init; }
}

