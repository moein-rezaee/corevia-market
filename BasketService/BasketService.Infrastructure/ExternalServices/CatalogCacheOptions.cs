namespace BasketService.Infrastructure.ExternalServices;

public sealed class CatalogCacheOptions
{
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Prefix for all catalog cache keys to avoid collisions across services/environments.
    /// </summary>
    public string KeyPrefix { get; set; } = "basket:catalog:";

    /// <summary>
    /// TTL for successful GetProduct results.
    /// </summary>
    public int ProductTtlSeconds { get; set; } = 300;

    /// <summary>
    /// TTL for ResolvePrices results (short-lived to avoid stale price risks).
    /// </summary>
    public int PriceTtlSeconds { get; set; } = 30;

    /// <summary>
    /// TTL for CheckAvailability results (very short).
    /// </summary>
    public int AvailabilityTtlSeconds { get; set; } = 2;

    /// <summary>
    /// TTL for negative cache entries (e.g., product not found / price not found).
    /// </summary>
    public int NegativeTtlSeconds { get; set; } = 10;
}

