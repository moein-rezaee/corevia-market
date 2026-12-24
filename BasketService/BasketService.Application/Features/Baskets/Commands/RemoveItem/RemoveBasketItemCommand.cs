using BasketService.Application.Features.Baskets.Dtos;
using MediatR;

namespace BasketService.Application.Features.Baskets.Commands.RemoveItem;

public sealed record RemoveBasketItemCommand(string UserId, Guid ItemId) : IRequest<BasketDto>;

