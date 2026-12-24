namespace CatalogService.Domain.Entities;

/// <summary>
/// اطلاعات قیمت محصول در مدل Aggregate
/// </summary>
public sealed record ProductPrice
{
    /// <summary>
    /// مبلغ قیمت
    /// </summary>
    public decimal Value { get; init; }

    /// <summary>
    /// واحد پولی (مثلاً تومان، ریال)
    /// </summary>
    public string Currency { get; init; } = string.Empty;

    /// <summary>
    /// عنوان نوع فروش (برای نمایش)
    /// </summary>
    public string SaleType { get; init; } = string.Empty;

    /// <summary>
    /// شناسه نوع فروش (نقدی، چکی 3 ماهه، چکی 6 ماهه و ...)
    /// </summary>
    public Guid? SaleTypeId { get; init; }

    /// <summary>
    /// شناسه واحد اندازه‌گیری (کیلوگرم، عدد، بسته و ...)
    /// </summary>
    public Guid? UnitId { get; init; }
}
