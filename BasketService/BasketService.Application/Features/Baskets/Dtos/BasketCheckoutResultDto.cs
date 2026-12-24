namespace BasketService.Application.Features.Baskets.Dtos;

public sealed record BasketCheckoutResultDto(
    Guid BasketId,
    Guid? OrderId,
    string? RedirectUrl);

