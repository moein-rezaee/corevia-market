namespace DidarSyncService.Application.Options;

public sealed class CatalogSyncOptions
{
    public const string SectionName = "CatalogSync";

    public bool Enabled { get; set; } = true;
    public int TimeoutSeconds { get; set; } = 60;
    public string ProductEndpoint { get; set; } = "v1/api/Product";
    public string ProductByCodeEndpointTemplate { get; set; } = "v1/api/Product/ByCode/{code}";
    public string? DefaultStockId { get; set; } = "1";
}
