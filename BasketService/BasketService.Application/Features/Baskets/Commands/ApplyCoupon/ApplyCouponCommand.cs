using BasketService.Application.Features.Baskets.Dtos;
using MediatR;

namespace BasketService.Application.Features.Baskets.Commands.ApplyCoupon;

public sealed record ApplyCouponCommand(string UserId, string CouponCode) : IRequest<BasketDto>;

