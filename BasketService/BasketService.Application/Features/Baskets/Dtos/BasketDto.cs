using BasketService.Domain.Entities;
using BasketService.Domain.Enums;

namespace BasketService.Application.Features.Baskets.Dtos;

public sealed record BasketDto(
    Guid Id,
    BasketStatus Status,
    string UserId,
    string? CouponCode,
    Guid? AddressId,
    DeliveryMethodType? DeliveryMethod,
    PaymentMethod? PaymentMethod,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    decimal TotalPrice,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal ShippingCost,
    string Currency,
    bool IsGuest,
    IReadOnlyCollection<BasketItemDto> Items);
