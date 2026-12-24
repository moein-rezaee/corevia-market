using BasketService.Application.Features.Baskets.Dtos;
using BasketService.Domain.Enums;
using MediatR;

namespace BasketService.Application.Features.Baskets.Commands.SetDeliveryMethod;

public sealed record SetDeliveryMethodCommand(string UserId, DeliveryMethodType DeliveryMethod) : IRequest<BasketDto>;

