namespace CatalogService.Domain.Entities;

public sealed record ProductMedia
{
    public string Url { get; init; } = string.Empty;
}
