using System.Text.Json;
using DidarSyncService.Application.Options;
using DidarSyncService.Domain.Ports;
using DidarSyncService.Infrastructure.Sepidar;
using HttpClientRestExtension.Abstractions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace DidarSyncService.Infrastructure.Tests;

public sealed class CatalogOrderDispatcherTests
{
    [Fact]
    public async Task CreateOrderAsync_DispatchesDidarOrderToOrderService()
    {
        var client = new FakeRestClient("""{"id":"sepidar-order-1"}""");
        var dispatcher = CreateDispatcher(client);

        var result = await dispatcher.CreateOrderAsync(CreateOrderInput(), CancellationToken.None);

        Assert.Equal("sepidar-order-1", result.SepidarOrderId);
        Assert.Equal("v1/api/Order", client.LastPath);
        Assert.NotNull(client.LastBody);

        using var payload = JsonDocument.Parse(JsonSerializer.Serialize(client.LastBody));
        var root = payload.RootElement;
        Assert.Equal("09120000000", root.GetProperty("customerPhone").GetString());
        Assert.Equal("currency-1", root.GetProperty("currencyId").GetString());
        Assert.Equal("sale-type-1", root.GetProperty("saleTypeId").GetString());
        Assert.Equal("stock-1", root.GetProperty("stockId").GetString());
        Assert.Equal("SKU-1", root.GetProperty("items")[0].GetProperty("itemId").GetString());
        Assert.Equal(100d, root.GetProperty("items")[0].GetProperty("netPrice").GetDouble());
    }

    [Fact]
    public async Task CreateOrderAsync_WhenLineSkuIsMissing_ReturnsMappingException()
    {
        var dispatcher = CreateDispatcher(new FakeRestClient("""{"id":"sepidar-order-1"}"""));
        var input = CreateOrderInput();
        input.Items[0].Sku = "";

        var exception = await Assert.ThrowsAsync<SepidarOrderDispatchMappingException>(() =>
            dispatcher.CreateOrderAsync(input, CancellationToken.None));

        Assert.Equal("MissingSku", exception.Code);
    }

    [Fact]
    public async Task CreateOrderAsync_ConvertsNumericSepidarDefaultsToBusinessIds()
    {
        var client = new FakeRestClient("""{"id":"sepidar-order-1"}""");
        var dispatcher = CreateDispatcher(
            client,
            new DidarOrderDispatchOptions
            {
                DefaultCurrencyId = "1",
                DefaultSaleTypeId = "1",
                DefaultStockId = "1"
            });

        await dispatcher.CreateOrderAsync(CreateOrderInput(), CancellationToken.None);

        using var payload = JsonDocument.Parse(JsonSerializer.Serialize(client.LastBody));
        var root = payload.RootElement;
        Assert.Equal("7aaa68ae-68ae-7baa-4064-07c066ef2d8d", root.GetProperty("currencyId").GetString());
        Assert.Equal("e9f46227-6227-e8f4-2680-5518c5b9e581", root.GetProperty("saleTypeId").GetString());
        Assert.Equal("e8679bcb-9bcb-e967-3d8f-485552277c55", root.GetProperty("stockId").GetString());
        Assert.Equal("e8679bcb-9bcb-e967-3d8f-485552277c55", root.GetProperty("items")[0].GetProperty("stockId").GetString());
        Assert.Equal("e9f46227-6227-e8f4-2680-5518c5b9e581", root.GetProperty("items")[0].GetProperty("saleTypeId").GetString());
    }

    private static CatalogOrderDispatcher CreateDispatcher(FakeRestClient client, DidarOrderDispatchOptions? dispatchOptions = null)
    {
        return new CatalogOrderDispatcher(
            new FakeRestClientFactory(client),
            Options.Create(new DidarSyncOptions
            {
                OrderDispatch = dispatchOptions ?? new DidarOrderDispatchOptions
                {
                    DefaultCurrencyId = "currency-1",
                    DefaultSaleTypeId = "sale-type-1",
                    DefaultStockId = "stock-1"
                }
            }),
            NullLogger<CatalogOrderDispatcher>.Instance);
    }

    private static DidarOrderSyncInput CreateOrderInput() => new()
    {
        DidarOrderId = "didar-invoice-1",
        DidarInvoiceId = "didar-invoice-1",
        DidarDealId = "didar-deal-1",
        OrderNumber = "INV-1",
        Status = "Approved",
        CreatedAt = DateTimeOffset.UtcNow,
        Customer = new DidarOrderCustomerInput
        {
            FullName = "Ali Ahmadi",
            Mobile = "09120000000"
        },
        Items =
        [
            new DidarOrderLineInput
            {
                Sku = "SKU-1",
                Title = "Product 1",
                Quantity = 1,
                UnitPrice = 100
            }
        ]
    };

    private sealed class FakeRestClientFactory(FakeRestClient client) : IHttpRestClientFactory
    {
        public IHttpRestClient GetDefault() => client;
        public IHttpRestClient Get(string provider) => client;
        public IReadOnlyCollection<string> GetAllProviders() => ["OrderService"];
    }

    private sealed class FakeRestClient(string response) : IHttpRestClient
    {
        public string? LastPath { get; private set; }
        public object? LastBody { get; private set; }

        public Task<string> GetAsync(string path, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<string> PostAsync(string path, object? body = null, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default)
        {
            LastPath = path;
            LastBody = body;
            return Task.FromResult(response);
        }

        public Task<string> PutAsync(string path, object? body = null, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<string> PatchAsync(string path, object? body = null, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<string> DeleteAsync(string path, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default) =>
            throw new NotSupportedException();
    }
}
