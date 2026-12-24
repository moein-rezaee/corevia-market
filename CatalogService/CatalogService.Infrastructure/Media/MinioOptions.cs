using System;

namespace CatalogService.Infrastructure.Media;

internal sealed class MinioOptions
{
    /// <summary>
    /// When false no MinIO call is ever made: product media resolves to an empty list immediately.
    /// Customers without a product-image store (for example ItPaj) turn this off so the product list,
    /// the Change Tracking handlers and the warmup never wait on an unreachable MinIO host.
    /// </summary>
    public bool Enabled { get; init; } = true;
    public string InternalBaseUrl { get; init; } = "http://minio:9000";
    public string Bucket { get; init; } = "nik-plus";
    public string ProductPrefixRoot { get; init; } = "product/";
    public string PublicBaseUrl { get; init; } = "https://nikplusco.ir/minio/nikplus/";
    public TimeSpan CacheTtl { get; init; } = TimeSpan.FromHours(24);
}
