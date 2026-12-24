namespace BasketService.Domain.Ports;

/// <summary>
/// Port for communicating with CatalogService to resolve prices and check stock availability.
/// </summary>
public interface ICatalogService
{
    /// <summary>
    /// Resolves prices for a batch of items.
    /// </summary>
    Task<IReadOnlyCollection<ResolvedPrice>> ResolvePricesAsync(
        IReadOnlyCollection<PriceRequest> items,
        CancellationToken cancellationToken);

    /// <summary>
    /// Checks stock availability for a batch of items.
    /// </summary>
    Task<IReadOnlyCollection<StockAvailability>> CheckAvailabilityAsync(
        IReadOnlyCollection<StockRequest> items,
        CancellationToken cancellationToken);

    /// <summary>
    /// Gets product details by ID.
    /// </summary>
    Task<ProductInfo?> GetProductAsync(string productId, CancellationToken cancellationToken);

    /// <summary>
    /// Validates items for checkout (bulk quantity and price validation).
    /// </summary>
    Task<CheckoutValidationResult> ValidateCheckoutAsync(
        IReadOnlyCollection<CheckoutItemRequest> items,
        CancellationToken cancellationToken);
}

public sealed record PriceRequest(string SaleTypeId, string ItemId, string? UnitId);

public sealed record ResolvedPrice(
    string SaleTypeId,
    string ItemId,
    string? UnitId,
    string? CurrencyId,
    decimal? Fee,
    bool Found);

public sealed record StockRequest(string ItemId, string? UnitId, decimal Quantity);

public sealed record StockAvailability(
    string ItemId,
    string? UnitId,
    decimal Quantity,
    bool Available,
    decimal? AvailableQuantity);

public sealed record CheckoutItemRequest(Guid ItemId, int RequestedQty, string? SaleTypeId, string? UnitId);

public sealed record CheckoutValidationResult(
    bool IsValid,
    IReadOnlyCollection<CheckoutItemResult> Items,
    IReadOnlyCollection<string> Errors);

public sealed record CheckoutItemResult(
    Guid ItemId,
    string? StockId,
    int RequestedQty,
    int AvailableQty,
    decimal UnitPrice,
    decimal TaxRate,
    decimal TaxAmount,
    decimal TotalPrice,
    bool IsAvailable,
    string? CurrencyId);

public sealed record ProductInfo(
    string Id,
    string Title,
    string? Code,
    decimal? Price,
    decimal? Stock,
    string? CurrencyId,
    decimal? TaxRate,
    string? ImageUrl);
