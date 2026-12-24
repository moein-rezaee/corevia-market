namespace OrderService.Infrastructure.CatalogResolver;

public sealed class CatalogResolverOptions
{
    public const string SectionName = "CatalogService";
    public string BaseUrl { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 30;
}
