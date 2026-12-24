namespace CatalogService.Infrastructure.Sepidar;

public sealed class SepidarOptions
{
    public string ProviderName { get; set; } = "sepidar";
    public string BaseUrl { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 120;
    public SepidarCacheTtlOptions CacheTtl { get; set; } = new();
    public SepidarPriceFilterOptions PriceFilters { get; set; } = new();
}

public sealed class SepidarCacheTtlOptions
{
    public int UnitsMinutes { get; set; } = 1440;
    public int CurrenciesMinutes { get; set; } = 1440;
    // Inventory is used during checkout; a day-old fallback can turn a valid
    // quotation into an invoice failure when Sepidar stock has changed.
    public int StocksMinutes { get; set; } = 5;
    public int SaleTypesMinutes { get; set; } = 1440;
    public int ItemsMinutes { get; set; } = 1;
    public int ItemsSnapshotMinutes { get; set; } = 5;
    public int PricesMinutes { get; set; } = 5;
    public int ProductsMinutes { get; set; } = 1;
    public int ProductsSnapshotMinutes { get; set; } = 5;
}

public sealed class SepidarPriceFilterOptions
{
    public decimal MinimumFee { get; set; } = 0;
}
