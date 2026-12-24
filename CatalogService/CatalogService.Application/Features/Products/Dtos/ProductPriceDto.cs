namespace CatalogService.Application.Features.Products.Dtos;

/// <summary>
/// DTO برای اطلاعات قیمت محصول
/// </summary>
/// <param name="Value">مبلغ قیمت</param>
/// <param name="Currency">واحد پولی (مثلاً تومان، ریال)</param>
/// <param name="SaleType">عنوان نوع فروش (برای نمایش)</param>
/// <param name="SaleTypeId">شناسه نوع فروش (نقدی، چکی 3 ماهه، ...)</param>
/// <param name="UnitId">شناسه واحد اندازه‌گیری (کیلوگرم، عدد، بسته، ...)</param>
public sealed record ProductPriceDto(
    decimal Value,
    string Currency,
    string SaleType,
    Guid? SaleTypeId,
    Guid? UnitId);
