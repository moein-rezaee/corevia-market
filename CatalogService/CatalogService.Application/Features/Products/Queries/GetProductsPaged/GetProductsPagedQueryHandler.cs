using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Features.Products.Dtos;
using CatalogService.Application.Features.Products.Mappers;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using MediatR;
using AppSortDirection = CatalogService.Application.Common.Sorting.SortDirection;
using DomainSortDirection = CatalogService.Domain.Common.SortDirection;

namespace CatalogService.Application.Features.Products.Queries.GetProductsPaged;

public sealed class GetProductsPagedQueryHandler(IProductRepository repository, IProductMediaResolver mediaResolver) : IRequestHandler<GetProductsPagedQuery, PagedResponse<ProductDto>>
{
    private readonly IProductRepository _repository = repository;
    private readonly IProductMediaResolver _mediaResolver = mediaResolver;

    public async Task<PagedResponse<ProductDto>> Handle(GetProductsPagedQuery request, CancellationToken cancellationToken)
    {
        var filter = new ProductFilter(
            request.Title,
            request.Category,
            request.Code,
            request.MinPrice,
            request.MaxPrice,
            request.IncludeInactive,
            request.StockId,
            request.ApplyCurrentFiscalYear,
            request.SaleTypeIds);
        var direction = request.SortDirection == AppSortDirection.Desc
            ? DomainSortDirection.Desc
            : DomainSortDirection.Asc;
        var sort = new ProductSort(request.SortBy, direction);

        var result = await _repository.GetPagedAsync(filter, sort, request.PageNumber, request.PageSize, cancellationToken)
            .ConfigureAwait(false);

        var products = result.Items.ToArray();
        var codes = products
            .Where(product => !HasAnyMediaUrl(product) && !string.IsNullOrWhiteSpace(product.Code))
            .Select(product => product.Code.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var mediaTasks = codes.ToDictionary(
            code => code,
            // Product cards must be populated on a cold cache as well. A cache-only
            // lookup leaves valid MinIO media invisible until a detail page or the
            // background warmup happens to populate the key.
            code => _mediaResolver.ResolveAndCacheAsync(code, cancellationToken),
            StringComparer.OrdinalIgnoreCase);

        await Task.WhenAll(mediaTasks.Values).ConfigureAwait(false);

        var enriched = products.Select(product =>
        {
            if (HasAnyMediaUrl(product) || string.IsNullOrWhiteSpace(product.Code))
            {
                return product;
            }

            var code = product.Code.Trim();
            if (!mediaTasks.TryGetValue(code, out var task))
            {
                return product;
            }

            var media = task.Result;
            return media.Count == 0 ? product : product with { Media = media };
        });

        var items = enriched.Select(ProductMapper.ToDto).ToArray();
        return new PagedResponse<ProductDto>(items, result.PageNumber, result.PageSize, result.TotalCount);
    }

    private static bool HasAnyMediaUrl(Product product)
    {
        return product.Media.Any(media => !string.IsNullOrWhiteSpace(media.Url));
    }
}
