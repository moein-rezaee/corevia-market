namespace OrderService.Domain.Ports;

public interface ICatalogResolver
{
    Task<CatalogDefaults> GetDefaultsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<ItemValidationResult>> ValidateItemsAsync(
        IReadOnlyCollection<string> itemIds,
        CancellationToken cancellationToken = default);

    Task<ProductResolutionResult?> ResolveProductByCodeAsync(
        string code,
        CancellationToken cancellationToken = default);
}

public sealed class CatalogDefaults
{
    public string? CurrencyId { get; init; }
    public string? SaleTypeId { get; init; }
    public string? StockId { get; init; }
    public string? WalletTopUpItemId { get; init; }

    public bool IsValid => !string.IsNullOrEmpty(CurrencyId)
        && !string.IsNullOrEmpty(SaleTypeId)
        && !string.IsNullOrEmpty(StockId);

    public bool HasWalletTopUpDefaults => IsValid && !string.IsNullOrEmpty(WalletTopUpItemId);
}

public sealed class ItemValidationResult
{
    public string ItemId { get; init; } = string.Empty;
    public bool Exists { get; init; }
    public string? Title { get; init; }
}

public sealed class ProductResolutionResult
{
    public string Code { get; init; } = string.Empty;
    public bool Exists { get; init; }
    public bool Active { get; init; }
    public string? ProductId { get; init; }
    public string? Title { get; init; }
}
