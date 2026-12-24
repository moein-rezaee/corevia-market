using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CatalogService.Application.Features.Products.Dtos;
using CatalogService.Application.Features.Products.Mappers;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using MediatR;

namespace CatalogService.Application.Features.Products.Queries.GetProductById;

public sealed class GetProductByIdQueryHandler : IRequestHandler<GetProductByIdQuery, ProductDto?>
{
    private readonly IProductRepository _repository;
    private readonly IProductMediaResolver _mediaResolver;

    public GetProductByIdQueryHandler(
        IProductRepository repository,
        IProductMediaResolver mediaResolver)
    {
        _repository = repository;
        _mediaResolver = mediaResolver;
    }

    public async Task<ProductDto?> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        var product = await _repository.GetByIdAsync(request.Id, request.StockId, request.ApplyCurrentFiscalYear, cancellationToken).ConfigureAwait(false);
        if (product is null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(product.Code))
        {
            var resolvedMedia = await _mediaResolver.ResolveAndCacheAsync(product.Code, cancellationToken).ConfigureAwait(false);
            var mergedMedia = MergeMedia(product.Media, resolvedMedia);
            if (mergedMedia.Count > 0)
            {
                product = product with { Media = mergedMedia };
            }
        }

        return ProductMapper.ToDto(product);
    }

    private static IReadOnlyCollection<ProductMedia> MergeMedia(
        IReadOnlyCollection<ProductMedia> existing,
        IReadOnlyCollection<ProductMedia> resolved)
    {
        var merged = new List<ProductMedia>(capacity: (existing?.Count ?? 0) + (resolved?.Count ?? 0));
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        AddUnique(existing, merged, seen);
        AddUnique(resolved, merged, seen);

        return merged;
    }

    private static void AddUnique(
        IReadOnlyCollection<ProductMedia>? source,
        List<ProductMedia> target,
        HashSet<string> seen)
    {
        if (source is null || source.Count == 0) return;

        foreach (var media in source)
        {
            var url = media?.Url?.Trim();
            if (string.IsNullOrWhiteSpace(url) || !seen.Add(url)) continue;
            target.Add(new ProductMedia { Url = url });
        }
    }

}
