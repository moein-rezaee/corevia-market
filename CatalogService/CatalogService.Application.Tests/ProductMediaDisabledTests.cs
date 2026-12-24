using Xunit;
using CatalogService.Infrastructure.Media;
using Microsoft.Extensions.Logging.Abstractions;

namespace CatalogService.Application.Tests;

public sealed class ProductMediaDisabledTests
{
    private sealed class ThrowingHandler : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            throw new InvalidOperationException("MinIO must not be called when product media is disabled.");
        }
    }

    [Fact]
    public async Task Disabled_resolver_returns_empty_without_calling_minio_or_the_cache()
    {
        var handler = new ThrowingHandler();
        var options = new MinioOptions { Enabled = false };
        var client = new MinioObjectListClient(new HttpClient(handler), options);
        // The cache is never reached on the disabled path, so null proves it is not touched.
        var resolver = new ProductMediaResolver(null!, client, options, NullLogger<ProductMediaResolver>.Instance);

        var resolved = await resolver.ResolveAndCacheAsync("11100010", CancellationToken.None);
        var cached = await resolver.GetCachedAsync("11100010", CancellationToken.None);

        Assert.Empty(resolved);
        Assert.NotNull(cached);
        Assert.Empty(cached!);
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public void Media_is_enabled_by_default_so_other_customers_keep_their_images()
        => Assert.True(new MinioOptions().Enabled);
}
