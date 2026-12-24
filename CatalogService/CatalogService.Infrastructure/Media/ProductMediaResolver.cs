using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CacheExtension.Abstractions;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.Media;

internal sealed class ProductMediaResolver : IProductMediaResolver
{
    private static readonly string[] AllowedExtensions = [".webp", ".jpg", ".jpeg", ".png"];

    private readonly ICacheService _cache;
    private readonly MinioObjectListClient _minio;
    private readonly MinioOptions _options;
    private readonly ILogger<ProductMediaResolver> _logger;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new(StringComparer.OrdinalIgnoreCase);

    public ProductMediaResolver(
        ICacheService cache,
        MinioObjectListClient minio,
        MinioOptions options,
        ILogger<ProductMediaResolver> logger)
    {
        _cache = cache;
        _minio = minio;
        _options = options;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<ProductMedia>?> GetCachedAsync(string productCode, CancellationToken cancellationToken)
    {
        if (!_options.Enabled) return Array.Empty<ProductMedia>();

        var code = NormalizeCode(productCode);
        if (string.IsNullOrWhiteSpace(code)) return null;

        var key = ProductMediaCacheKeys.ProductImages(code);
        var urls = await _cache.GetAsync<string[]>(key, cancellationToken).ConfigureAwait(false);
        if (urls is null) return null;

        return urls.Select(url => new ProductMedia { Url = url }).ToArray();
    }

    public async Task<IReadOnlyCollection<ProductMedia>> ResolveAndCacheAsync(string productCode, CancellationToken cancellationToken)
    {
        if (!_options.Enabled) return Array.Empty<ProductMedia>();

        var code = NormalizeCode(productCode);
        if (string.IsNullOrWhiteSpace(code)) return Array.Empty<ProductMedia>();

        var key = ProductMediaCacheKeys.ProductImages(code);
        var cached = await _cache.GetAsync<string[]>(key, cancellationToken).ConfigureAwait(false);
        if (cached is not null)
        {
            return cached.Select(url => new ProductMedia { Url = url }).ToArray();
        }

        var gate = _locks.GetOrAdd(code, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            cached = await _cache.GetAsync<string[]>(key, cancellationToken).ConfigureAwait(false);
            if (cached is not null)
            {
                return cached.Select(url => new ProductMedia { Url = url }).ToArray();
            }

            var prefix = BuildProductPrefix(code);
            var keys = await _minio.ListKeysAsync(prefix, cancellationToken).ConfigureAwait(false);

            var imageKeys = keys
                .Where(IsSupportedImageKey)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(key => key, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var urls = imageKeys
                .Select(BuildPublicUrl)
                .Where(url => !string.IsNullOrWhiteSpace(url))
                .ToArray();

            await _cache.SetAsync(key, urls, _options.CacheTtl, cancellationToken).ConfigureAwait(false);

            _logger.LogInformation("Resolved {Count} product images for code {Code}", urls.Length, code);
            return urls.Select(url => new ProductMedia { Url = url }).ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to resolve product images for code {Code}", code);
            return Array.Empty<ProductMedia>();
        }
        finally
        {
            gate.Release();
        }
    }

    private string BuildProductPrefix(string code)
    {
        var root = _options.ProductPrefixRoot.Trim().TrimStart('/').TrimEnd('/') + "/";
        return $"{root}{code.Trim()}/";
    }

    private static string NormalizeCode(string code) => (code ?? string.Empty).Trim();

    private static bool IsSupportedImageKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return false;
        var normalized = key.Trim();
        return AllowedExtensions.Any(ext => normalized.EndsWith(ext, StringComparison.OrdinalIgnoreCase));
    }

    private string BuildPublicUrl(string key)
    {
        var baseUrl = _options.PublicBaseUrl.Trim().TrimEnd('/') + "/";
        var path = string.Join(
            "/",
            key.Trim().TrimStart('/').Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Select(Uri.EscapeDataString));
        // Force browsers/CDNs to fetch the list produced by the new resolver.
        return $"{baseUrl}{path}?media-v=2";
    }
}
