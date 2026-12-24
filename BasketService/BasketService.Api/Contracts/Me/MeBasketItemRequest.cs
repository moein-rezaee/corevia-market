namespace BasketService.Api.Contracts.Me;

public sealed class MeBasketItemRequest
{
    /// <summary>
    /// شناسه محصول (همان ItemId)
    /// </summary>
    public Guid ItemId { get; init; }

    /// <summary>
    /// نوع فروش (نقدی، چکی 3 ماهه، چکی 6 ماهه و ...)
    /// </summary>
    public Guid? SaleTypeId { get; init; }

    /// <summary>
    /// واحد اندازه‌گیری (کیلوگرم، عدد، بسته و ...)
    /// </summary>
    public Guid? UnitId { get; init; }

    public decimal Quantity { get; init; }
}
