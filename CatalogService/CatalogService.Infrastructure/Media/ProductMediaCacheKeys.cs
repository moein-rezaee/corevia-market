namespace CatalogService.Infrastructure.Media;

internal static class ProductMediaCacheKeys
{
    // v2 bypasses image lists written by the old image_1-only resolver.
    public static string ProductImages(string productCode) => $"catalog:product-images:v2:{productCode}";
    public const string WarmupCursorProducts = "catalog:product-images:warmup:products:page";
}
