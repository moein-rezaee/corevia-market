namespace CatalogService.Domain.Entities;

public sealed record ItemFilter(
    string? Title,
    string? Code,
    string? Barcode,
    bool? IsActive,
    bool? IsSellable);
