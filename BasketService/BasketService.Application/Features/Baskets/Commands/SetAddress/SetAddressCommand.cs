using BasketService.Application.Features.Baskets.Dtos;
using MediatR;

namespace BasketService.Application.Features.Baskets.Commands.SetAddress;

public sealed record SetAddressCommand(string UserId, Guid AddressId) : IRequest<BasketDto>;

