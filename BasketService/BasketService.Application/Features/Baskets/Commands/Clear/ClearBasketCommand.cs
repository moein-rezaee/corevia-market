using BasketService.Application.Features.Baskets.Dtos;
using MediatR;

namespace BasketService.Application.Features.Baskets.Commands.Clear;

public sealed record ClearBasketCommand(string UserId) : IRequest<BasketDto>;

