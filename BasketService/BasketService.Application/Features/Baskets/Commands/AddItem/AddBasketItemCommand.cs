using BasketService.Application.Features.Baskets.Dtos;
using MediatR;

namespace BasketService.Application.Features.Baskets.Commands.AddItem;

public sealed record AddBasketItemCommand(
    string UserId,
    Guid ItemId,
    Guid? SaleTypeId,
    Guid? UnitId,
    decimal Quantity) : IRequest<BasketDto>;
