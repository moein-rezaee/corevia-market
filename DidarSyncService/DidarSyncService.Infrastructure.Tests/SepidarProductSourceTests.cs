using DidarSyncService.Application.Options;
using DidarSyncService.Infrastructure.Sepidar;
using HttpClientRestExtension.Abstractions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace DidarSyncService.Infrastructure.Tests;

public sealed class SepidarProductSourceTests
{
    [Fact]
    public async Task FetchProductBatchAsync_WhenCatalogServiceReturnsArray_ParsesProducts()
    {
        var restClient = new RecordingRestClient(_ =>
            """
            [
              {
                "id": "10",
                "code": "SKU-10",
                "title": "Shoe",
                "isActive": true,
                "stock": 5,
                "consumerFee": 250000,
                "unitTitle": "عدد"
              }
            ]
            """);
        var source = new SepidarProductSource(
            new TestRestClientFactory(restClient),
            Options.Create(new CatalogSyncOptions
            {
                ProductEndpoint = "v1/api/Product",
                DefaultStockId = "1"
            }),
            NullLogger<SepidarProductSource>.Instance);

        var (products, totalCount) = await source.FetchProductBatchAsync(1, 100, CancellationToken.None);

        Assert.Equal(1, totalCount);
        var product = Assert.Single(products);
        Assert.Equal("10", product.ProviderProductId);
        Assert.Equal("SKU-10", product.Code);
        Assert.Equal("Shoe", product.Title);
        Assert.Equal(5, product.StockQuantity);
        Assert.Equal(250000, product.RegularPrice);
        Assert.Single(restClient.Requests);
        Assert.Equal("v1/api/Product", restClient.Requests[0].Path);
        Assert.Equal("1", restClient.Requests[0].Query?["stockId"]);
    }

    [Fact]
    public async Task FetchProductByCodeAsync_UsesCatalogServiceByCodeRoute()
    {
        var restClient = new RecordingRestClient(_ =>
            """
            {
              "id": "11",
              "code": "SKU-11",
              "title": "Bag",
              "isActive": true,
              "stock": 2,
              "consumerFee": 100000
            }
            """);
        var source = new SepidarProductSource(
            new TestRestClientFactory(restClient),
            Options.Create(new CatalogSyncOptions
            {
                ProductByCodeEndpointTemplate = "v1/api/Product/ByCode/{code}",
                DefaultStockId = "1"
            }),
            NullLogger<SepidarProductSource>.Instance);

        var product = await source.FetchProductByCodeAsync("sku-11", CancellationToken.None);

        Assert.NotNull(product);
        Assert.Equal("11", product.ProviderProductId);
        Assert.Equal("SKU-11", product.Code);
        Assert.Single(restClient.Requests);
        Assert.Equal("v1/api/Product/ByCode/sku-11", restClient.Requests[0].Path);
    }

    private sealed class RecordingRestClient(Func<RestRequest, string> responder) : IHttpRestClient
    {
        public List<RestRequest> Requests { get; } = [];

        public Task<string> GetAsync(string path, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default)
        {
            var request = new RestRequest(path, query);
            Requests.Add(request);
            return Task.FromResult(responder(request));
        }

        public Task<string> PostAsync(string path, object? body = null, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<string> PutAsync(string path, object? body = null, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<string> PatchAsync(string path, object? body = null, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<string> DeleteAsync(string path, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default) =>
            throw new NotSupportedException();
    }

    private sealed class TestRestClientFactory(IHttpRestClient client) : IHttpRestClientFactory
    {
        public IHttpRestClient GetDefault() => client;

        public IHttpRestClient Get(string provider) => client;

        public IReadOnlyCollection<string> GetAllProviders() => ["CatalogService"];
    }

    private sealed record RestRequest(string Path, IDictionary<string, string?>? Query);
}
