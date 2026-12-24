using BasketService.Application.Features.Baskets.Dtos;
using MediatR;

namespace BasketService.Application.Features.Baskets.Commands.MergeGuestBasket;

public sealed record MergeGuestBasketCommand(
    string UserId,
    IReadOnlyCollection<GuestBasketItemRequest> GuestBasketItems) : IRequest<BasketDto>;

public sealed record GuestBasketItemRequest(
    Guid ItemId,
    Guid? SaleTypeId,
    Guid? UnitId,
    decimal Quantity);
