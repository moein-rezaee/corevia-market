namespace CatalogService.Domain.Entities;

public sealed record Unit
{
    public string Id { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
}
