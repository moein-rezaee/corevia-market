namespace CatalogService.Application.Common.Configuration;

public sealed class ProductVisibilityOptions
{
    public const string SectionName = "ProductVisibility";

    /// <summary>
    /// Products below this stock level remain visible but are treated as unavailable.
    /// </summary>
    public decimal MinimumStock { get; set; } = 5m;
}
