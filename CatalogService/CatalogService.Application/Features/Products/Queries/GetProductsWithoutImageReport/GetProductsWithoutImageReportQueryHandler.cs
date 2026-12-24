using System;
using CatalogService.Application.Features.Products.Dtos;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CatalogService.Application.Features.Products.Queries.GetProductsWithoutImageReport;

public sealed class GetProductsWithoutImageReportQueryHandler : IRequestHandler<GetProductsWithoutImageReportQuery, IReadOnlyCollection<ProductWithoutImageRowDto>>
{
    private const int RemoteResolveTimeoutSeconds = 4;
    private const int RemoteResolveMaxParallelism = 8;

    private readonly IProductRepository _repository;
    private readonly IProductMediaResolver _mediaResolver;
    private readonly ILogger<GetProductsWithoutImageReportQueryHandler> _logger;

    public GetProductsWithoutImageReportQueryHandler(
        IProductRepository repository,
        IProductMediaResolver mediaResolver,
        ILogger<GetProductsWithoutImageReportQueryHandler> logger)
    {
        _repository = repository;
        _mediaResolver = mediaResolver;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<ProductWithoutImageRowDto>> Handle(
        GetProductsWithoutImageReportQuery request,
        CancellationToken cancellationToken)
    {
        var products = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var productArray = products.ToArray();

        var codes = productArray
            .Where(product => !string.IsNullOrWhiteSpace(product.Code))
            .Select(product => product.Code.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var mediaCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var unresolvedCandidates = new List<string>(capacity: codes.Length);
        foreach (var code in codes)
        {
            var cachedMedia = await _mediaResolver.GetCachedAsync(code, cancellationToken).ConfigureAwait(false);
            var cachedCount = CountValidMedia(cachedMedia);
            if (cachedCount > 0)
            {
                mediaCounts[code] = cachedCount;
                continue;
            }

            unresolvedCandidates.Add(code);
        }

        if (unresolvedCandidates.Count > 0)
        {
            var options = new ParallelOptions
            {
                MaxDegreeOfParallelism = RemoteResolveMaxParallelism,
                CancellationToken = cancellationToken
            };

            await Parallel.ForEachAsync(unresolvedCandidates, options, async (code, ct) =>
            {
                try
                {
                    using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    timeoutCts.CancelAfter(TimeSpan.FromSeconds(RemoteResolveTimeoutSeconds));

                    var resolved = await _mediaResolver.ResolveAndCacheAsync(code, timeoutCts.Token).ConfigureAwait(false);
                    var resolvedCount = CountValidMedia(resolved);

                    if (resolvedCount <= 0)
                    {
                        return;
                    }

                    lock (mediaCounts)
                    {
                        mediaCounts[code] = resolvedCount;
                    }
                }
                catch (OperationCanceledException)
                {
                    _logger.LogDebug("Remote media resolve timed out for product code {Code}.", code);
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Remote media resolve failed for product code {Code}.", code);
                }
            }).ConfigureAwait(false);
        }

        var rows = new List<ProductWithoutImageRowDto>(capacity: productArray.Length);
        foreach (var product in productArray)
        {
            var existingCount = CountValidMedia(product.Media);
            var resolvedCount = 0;

            if (!string.IsNullOrWhiteSpace(product.Code))
            {
                var code = product.Code.Trim();
                if (mediaCounts.TryGetValue(code, out var count))
                {
                    resolvedCount = count;
                }
            }

            var imageCount = Math.Max(existingCount, resolvedCount);
            if (imageCount > 0)
            {
                continue;
            }

            rows.Add(new ProductWithoutImageRowDto(
                Title: product.Title,
                Code: product.Code,
                Stock: product.Stock,
                ImageCount: imageCount));
        }

        return rows
            .OrderBy(row => row.Code, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static int CountValidMedia(IReadOnlyCollection<ProductMedia>? media)
    {
        if (media is null || media.Count == 0)
        {
            return 0;
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in media)
        {
            var url = item?.Url?.Trim();
            if (string.IsNullOrWhiteSpace(url))
            {
                continue;
            }

            seen.Add(url);
        }

        return seen.Count;
    }
}
