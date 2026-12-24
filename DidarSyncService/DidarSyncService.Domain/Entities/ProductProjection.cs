using DidarSyncService.Domain.Ports;

namespace DidarSyncService.Domain.Entities;

public sealed record ProductProjection
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid SnapshotId { get; init; }
    public required string Provider { get; init; }
    public required string ProviderProductId { get; init; }
    public required string ProviderProductCode { get; init; }
    public required string ProductTitle { get; init; }
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
    public decimal StockQuantity { get; init; }
    public decimal RegularPrice { get; init; }
    public string? UnitTitle { get; init; }
    public string? CategoryTitle { get; init; }
    public string? ImageUrl { get; init; }
    public decimal? Weight { get; init; }
    public string? RawVersionHash { get; init; }
    public string? RawPayload { get; init; }
    public bool IsDeleted { get; init; }
    public DateTimeOffset? DeletedAt { get; init; }

    public static ProductProjection FromSyncInput(string provider, Guid snapshotId, DidarProductSyncInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return new ProductProjection
        {
            SnapshotId = snapshotId,
            Provider = provider,
            ProviderProductId = input.ProviderProductId,
            ProviderProductCode = input.Code,
            ProductTitle = input.Title,
            Description = input.Description,
            IsActive = input.IsActive,
            StockQuantity = input.StockQuantity,
            RegularPrice = input.RegularPrice,
            UnitTitle = input.UnitTitle,
            CategoryTitle = input.CategoryTitle,
            ImageUrl = input.ImageUrl,
            Weight = input.Weight,
            RawVersionHash = input.RawVersionHash,
            RawPayload = input.RawPayload
        };
    }

    public DidarProductSyncInput ToSyncInput()
    {
        return new DidarProductSyncInput
        {
            ProviderProductId = ProviderProductId,
            Code = ProviderProductCode,
            Title = ProductTitle,
            Description = Description,
            IsActive = IsActive,
            StockQuantity = StockQuantity,
            RegularPrice = RegularPrice,
            UnitTitle = UnitTitle,
            CategoryTitle = CategoryTitle,
            ImageUrl = ImageUrl,
            Weight = Weight,
            SnapshotId = SnapshotId,
            RawVersionHash = RawVersionHash,
            RawPayload = RawPayload
        };
    }
}
