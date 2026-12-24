using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Common.Sorting;
using CatalogService.Application.Features.Products.Queries.GetProductsPaged;
using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using Xunit;
using ApplicationSortDirection = CatalogService.Application.Common.Sorting.SortDirection;

namespace CatalogService.Application.Tests;

public sealed class GetProductsPagedQueryHandlerTests
{
    [Fact]
    public async Task Handle_resolves_product_media_when_the_list_cache_is_cold()
    {
        const string productCode = "90000580";
        const string imageUrl = "https://nikplusco.ir/minio/nikplus/product/90000580/image_1.webp?media-v=2";

        var repository = new StubProductRepository(new Product
        {
            Id = "product-id",
            Code = productCode,
            Title = "محصول دارای تصویر",
            IsActive = true,
            IsSellable = true,
            HasStockSourceValue = false,
            ItemType = ItemType.Goods,
            Prices = [new ProductPrice { Value = 100_000m, Currency = "ریال", SaleType = "فروش نقدی" }]
        });
        var mediaResolver = new StubProductMediaResolver(imageUrl);
        var handler = new GetProductsPagedQueryHandler(repository, mediaResolver);

        var result = await handler.Handle(
            new GetProductsPagedQuery(
                Title: null,
                Category: null,
                Code: null,
                MinPrice: null,
                MaxPrice: null,
                IncludeInactive: false,
                StockId: null,
                ApplyCurrentFiscalYear: false,
                SortBy: ProductSortField.Stock,
                SortDirection: ApplicationSortDirection.Desc,
                PageNumber: 1,
                PageSize: 20),
            CancellationToken.None);

        var product = Assert.Single(result.Items);
        var media = Assert.Single(product.Media);

        Assert.Equal(imageUrl, media.Url);
        Assert.False(product.HasStockSourceValue);
        Assert.Equal([productCode], mediaResolver.ResolvedCodes);
    }

    private sealed class StubProductRepository(Product product) : IProductRepository
    {
        public Task<PagedResult<Product>> GetPagedAsync(
            ProductFilter filter,
            ProductSort sort,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken)
            => Task.FromResult(new PagedResult<Product>([product], pageNumber, pageSize, 1));

        public Task<Product?> GetByIdAsync(string id, string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken)
            => Task.FromResult<Product?>(null);

        public Task<Product?> GetByCodeAsync(string code, string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken)
            => Task.FromResult<Product?>(null);

        public Task<IReadOnlyCollection<Product>> GetAllAsync(CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyCollection<Product>>([product]);
    }

    private sealed class StubProductMediaResolver(string imageUrl) : IProductMediaResolver
    {
        public List<string> ResolvedCodes { get; } = [];

        public Task<IReadOnlyCollection<ProductMedia>?> GetCachedAsync(
            string productCode,
            CancellationToken cancellationToken)
            => Task.FromException<IReadOnlyCollection<ProductMedia>?>(
                new InvalidOperationException("The paged product handler must resolve cold media caches."));

        public Task<IReadOnlyCollection<ProductMedia>> ResolveAndCacheAsync(
            string productCode,
            CancellationToken cancellationToken)
        {
            ResolvedCodes.Add(productCode);
            IReadOnlyCollection<ProductMedia> media = [new ProductMedia { Url = imageUrl }];
            return Task.FromResult(media);
        }
    }
}
