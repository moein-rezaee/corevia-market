using BasketService.Application.Features.Baskets.Dtos;
using BasketService.Domain.Entities;
using BasketService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;

namespace BasketService.Application.Features.Baskets.Commands.ApplyCoupon;

public sealed class ApplyCouponCommandHandler : IRequestHandler<ApplyCouponCommand, BasketDto>
{
    private readonly IBasketRepository _repository;

    public ApplyCouponCommandHandler(IBasketRepository repository)
    {
        _repository = repository;
    }

    public async Task<BasketDto> Handle(ApplyCouponCommand request, CancellationToken cancellationToken)
    {
        // Coupon functionality is currently INACTIVE
        // This will be enabled when CouponService is implemented
        throw new NotImplementedFeatureException("Coupon functionality is not yet available. Please try again later.");
    }
}
