using BasketService.Application.Features.Baskets.Dtos;
using MediatR;

namespace BasketService.Application.Features.Baskets.Queries.GetCurrent;

public sealed record GetCurrentBasketQuery(string UserId) : IRequest<BasketDto>;
