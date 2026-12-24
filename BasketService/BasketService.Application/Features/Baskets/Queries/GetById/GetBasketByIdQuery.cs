using BasketService.Application.Features.Baskets.Dtos;
using MediatR;

namespace BasketService.Application.Features.Baskets.Queries.GetById;

public sealed record GetBasketByIdQuery(Guid Id) : IRequest<BasketDto?>;

