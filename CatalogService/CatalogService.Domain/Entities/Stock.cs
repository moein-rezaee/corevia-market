namespace CatalogService.Domain.Entities;

public sealed record Stock
{
    public string Id { get; init; } = string.Empty;
    public int Code { get; init; }
    public string Title { get; init; } = string.Empty;
    public bool IsActive { get; init; }
}
