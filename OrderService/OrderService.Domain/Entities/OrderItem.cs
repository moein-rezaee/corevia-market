namespace OrderService.Domain.Entities;

public sealed class OrderItem
{
    public string Id { get; set; } = string.Empty;

    public string? ItemId { get; set; }
    public string? ItemTitle { get; set; }
    public string? Description { get; set; }
    public string? TracingId { get; set; }
    public string? StockId { get; set; }

    /// <summary>
    /// شناسه نوع فروش (نقدی، چکی 3 ماهه، چکی 6 ماهه و ...)
    /// این فیلد مشخص می‌کند که کاربر کدام گزینه قیمت را انتخاب کرده است
    /// </summary>
    public string? SaleTypeId { get; set; }

    /// <summary>
    /// شناسه واحد اندازه‌گیری (کیلوگرم، عدد، بسته و ...)
    /// </summary>
    public string? UnitId { get; set; }

    public double Quantity { get; set; }
    public double? SecondaryQuantity { get; set; }
    public double Fee { get; set; }
    public double Price { get; set; }
    public double Discount { get; set; }
    public double? Tax { get; set; }
    public double? Duty { get; set; }
    public double? Addition { get; set; }
    public double NetPrice { get; set; }
    public int? DiscountParentRef { get; set; }
    public int? DiscountInvoiceItemRef { get; set; }
    public int? ProductPackRef { get; set; }
    public int? RowId { get; set; }
}

