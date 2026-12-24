namespace DidarSyncService.Domain.Ports;

public sealed class DidarProductSyncInput
{
    public string ProviderProductId { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public decimal StockQuantity { get; set; }
    public decimal RegularPrice { get; set; }
    public string? UnitTitle { get; set; }
    public string? CategoryTitle { get; set; }
    public string? ImageUrl { get; set; }
    public decimal? Weight { get; set; }
    public Guid? SnapshotId { get; set; }
    public string? RawVersionHash { get; set; }
    public string? RawPayload { get; set; }
}
