using BasketService.Application.Features.Baskets.Dtos;
using BasketService.Domain.Entities;
using MediatR;

namespace BasketService.Application.Features.Baskets.Commands.SetPaymentMethod;

public sealed record SetPaymentMethodCommand(string UserId, PaymentMethod PaymentMethod) : IRequest<BasketDto>;

