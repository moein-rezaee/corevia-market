using BasketService.Application.Features.Baskets.Dtos;
using MediatR;

namespace BasketService.Application.Features.Baskets.Commands.UpdateItem;

public sealed record UpdateBasketItemCommand(
    string UserId,
    Guid ItemId,
    decimal Quantity) : IRequest<BasketDto>;

