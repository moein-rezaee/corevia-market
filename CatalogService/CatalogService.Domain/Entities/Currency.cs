namespace CatalogService.Domain.Entities;

public sealed record Currency
{
    public string Id { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public bool IsMain { get; init; }
    public int PrecisionCount { get; init; }
}
