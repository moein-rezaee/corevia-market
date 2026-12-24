using BasketService.Domain.Enums;

namespace BasketService.Domain.Entities;

public sealed class Basket
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty; // شناسه کاربر
    public BasketStatus Status { get; set; } = BasketStatus.Active; // وضعیت سبد
    public string? CouponCode { get; set; } // کد تخفیف
    public Guid? AddressId { get; set; } // آدرس انتخابی
    public DeliveryMethodType? DeliveryMethod { get; set; } // روش ارسال
    public PaymentMethod? PaymentMethod { get; set; } // روش پرداخت
    public DateTimeOffset CreatedAt { get; set; } // زمان ایجاد
    public DateTimeOffset UpdatedAt { get; set; } // زمان آخرین تغییر

    public decimal TotalPrice { get; set; } // مجموع قیمت آیتم‌ها
    public decimal DiscountAmount { get; set; } // مجموع تخفیف
    public decimal TaxAmount { get; set; } // مجموع مالیات
    public decimal ShippingCost { get; set; } // هزینه ارسال
    public string Currency { get; set; } = "IRR"; // واحد پول
    public bool IsGuest { get; set; } // آیا سبد مهمان است؟

    public ICollection<BasketItem> Items { get; set; } = new List<BasketItem>();
}
