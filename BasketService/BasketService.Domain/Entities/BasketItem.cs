namespace BasketService.Domain.Entities;

public sealed class BasketItem
{
    public Guid Id { get; set; }
    public Guid BasketId { get; set; }
    public Basket Basket { get; set; } = null!;

    public Guid ItemId { get; set; } // شناسه آیتم (همان SKU یا مدل خاص)
    public Guid? SaleTypeId { get; set; } // نوع فروش
    public Guid? UnitId { get; set; } // واحد اندازه‌گیری

    public decimal Quantity { get; set; } // تعداد
    public decimal? UnitPrice { get; set; } // قیمت واحد
    public decimal? NetPrice { get; set; } // قیمت نهایی

    public string? TitleSnapshot { get; set; } // عنوان محصول در زمان افزودن به سبد
    public string? ImageUrlSnapshot { get; set; } // تصویر محصول در زمان افزودن به سبد
    public string? ImageUrl { get; set; } // تصویر محصول (deprecated - use ImageUrlSnapshot)
    public string? ProductSnapshot { get; set; } // اطلاعات کامل محصول به صورت JSON
    public decimal? DiscountPercent { get; set; } // درصد تخفیف
    public decimal? TaxAmount { get; set; } // مالیات آیتم
    public decimal? MaxQuantity { get; set; } // حداکثر تعداد مجاز
}

