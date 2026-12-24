using System.Net;
using System.Text;
using System.Text.Json;
using DidarSyncService.Application.Options;
using DidarSyncService.Domain.Ports;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace DidarSyncService.Infrastructure.Didar.Tests;

public sealed class DidarProductGatewayTests
{
    [Fact]
    public async Task FindProductByCodeAsync_searches_with_from_limit_criteria_and_api_key()
    {
        var handler = new RecordingHandler(JsonResponse("""
        {
          "Response": {
            "TotalCount": 1,
            "List": [
              {
                "Id": "product-1",
                "Code": "sku-1",
                "Title": "Test product"
              }
            ]
          }
        }
        """));
        var gateway = CreateGateway(handler);

        var result = await gateway.FindProductByCodeAsync(" sku-1 ");

        Assert.NotNull(result);
        Assert.Equal("product-1", result.DidarProductId);
        Assert.Equal("sku-1", result.Code);
        Assert.Equal("Test product", result.Title);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/api/product/search", request.Uri.AbsolutePath);
        Assert.Contains("apikey=secret", request.Uri.Query);
        Assert.Equal(0, request.Body.GetProperty("From").GetInt32());
        Assert.Equal(1, request.Body.GetProperty("Limit").GetInt32());
        Assert.Equal("sku-1", request.Body.GetProperty("Criteria").GetProperty("Code").GetString());
        Assert.Equal("sku-1", request.Body.GetProperty("Criteria").GetProperty("SKU").GetString());
        Assert.Equal("sku-1", request.Body.GetProperty("Criteria").GetProperty("ProductCode").GetString());
        Assert.Equal("sku-1", request.Body.GetProperty("Criteria").GetProperty("Keywords").GetString());
        Assert.False(request.Headers.Contains("Authorization"));
    }

    [Fact]
    public async Task FindProductByCodeAsync_returns_null_when_response_has_no_product_id()
    {
        var handler = new RecordingHandler(JsonResponse("""
        {
          "Response": {
            "TotalCount": 1,
            "List": [
              {
                "Code": "sku-1",
                "Title": "Product without id"
              }
            ]
          }
        }
        """));
        var gateway = CreateGateway(handler);

        var result = await gateway.FindProductByCodeAsync("sku-1");

        Assert.Null(result);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task FindProductByCodeAsync_selects_exact_code_match_from_search_results()
    {
        var handler = new RecordingHandler(JsonResponse("""
        {
          "Response": {
            "TotalCount": 2,
            "List": [
              {
                "Id": "product-wrong",
                "Code": "other-sku",
                "Title": "Wrong product"
              },
              {
                "Id": "product-exact",
                "Code": "sku-1",
                "Title": "Exact product"
              }
            ]
          }
        }
        """));
        var gateway = CreateGateway(handler);

        var result = await gateway.FindProductByCodeAsync("sku-1");

        Assert.NotNull(result);
        Assert.Equal("product-exact", result.DidarProductId);
        Assert.Equal("sku-1", result.Code);
        Assert.Equal("Exact product", result.Title);
    }

    [Fact]
    public async Task FindProductByCodeAsync_returns_null_when_search_result_code_does_not_match()
    {
        var handler = new RecordingHandler(JsonResponse("""
        {
          "Response": {
            "TotalCount": 1,
            "List": [
              {
                "Id": "product-wrong",
                "Code": "other-sku",
                "Title": "Wrong product"
              }
            ]
          }
        }
        """));
        var gateway = CreateGateway(handler);

        var result = await gateway.FindProductByCodeAsync("sku-1");

        Assert.Null(result);
    }

    [Fact]
    public async Task CreateProductAsync_posts_official_product_wrapper_to_save_endpoint()
    {
        var handler = new RecordingHandler(JsonResponse("""
        {
          "Response": {
            "Product": {
              "Id": "product-created"
            }
          }
        }
        """));
        var gateway = CreateGateway(handler);

        var result = await gateway.CreateProductAsync(CreateInput());

        Assert.Equal("product-created", result.DidarProductId);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/api/product/save", request.Uri.AbsolutePath);
        Assert.Contains("apikey=secret", request.Uri.Query);
        var product = request.Body.GetProperty("Product");
        Assert.Equal("sku-1", product.GetProperty("Code").GetString());
        Assert.Equal("Test product", product.GetProperty("Title").GetString());
        Assert.Equal("Unit", product.GetProperty("Unit").GetString());
        Assert.Equal(1000m, product.GetProperty("UnitPrice").GetDecimal());
        Assert.Equal("category-1", product.GetProperty("ProductCategoryId").GetString());
        Assert.False(product.TryGetProperty("Fields", out _));
        Assert.False(product.TryGetProperty("Id", out _));
    }

    [Fact]
    public async Task CreateProductAsync_uses_default_didar_unit_when_source_unit_is_missing()
    {
        var handler = new RecordingHandler(JsonResponse("""
        {
          "Response": {
            "Product": {
              "Id": "product-created"
            }
          }
        }
        """));
        var gateway = CreateGateway(handler);
        var input = CreateInput();
        input.UnitTitle = null;

        await gateway.CreateProductAsync(input);

        var product = Assert.Single(handler.Requests).Body.GetProperty("Product");
        Assert.Equal("عدد", product.GetProperty("Unit").GetString());
    }

    [Fact]
    public async Task CreateProductAsync_sends_unit_price_as_integer_number()
    {
        var handler = new RecordingHandler(JsonResponse("""
        {
          "Response": {
            "Product": {
              "Id": "product-created"
            }
          }
        }
        """));
        var gateway = CreateGateway(handler);
        var input = CreateInput();
        input.RegularPrice = 1000.55m;

        await gateway.CreateProductAsync(input);

        var unitPrice = Assert.Single(handler.Requests).Body.GetProperty("Product").GetProperty("UnitPrice");
        Assert.Equal(JsonValueKind.Number, unitPrice.ValueKind);
        Assert.Equal(1001, unitPrice.GetInt64());
        Assert.Equal("1001", unitPrice.GetRawText());
    }

    [Fact]
    public async Task CreateProductAsync_uses_title_description_fallback()
    {
        var handler = new RecordingHandler(JsonResponse("""
        {
          "Response": {
            "Product": {
              "Id": "product-created"
            }
          }
        }
        """));
        var gateway = CreateGateway(handler);
        var input = CreateInput();
        input.Description = null;

        await gateway.CreateProductAsync(input);

        var product = Assert.Single(handler.Requests).Body.GetProperty("Product");
        Assert.Equal("Test product", product.GetProperty("Description").GetString());
    }

    [Fact]
    public async Task UpdateProductAsync_includes_product_id_in_payload_and_route_when_configured()
    {
        var handler = new RecordingHandler(JsonResponse("""
        {
          "Response": {
            "Id": "product-updated"
          }
        }
        """));
        var gateway = CreateGateway(handler, new DidarApiOptions
        {
            ApiKey = "secret",
            RateLimitPerMinute = 0,
            RetryCount = 0,
            ProductUpdateEndpoint = "api/product/save/{id}",
            DefaultProductCategoryId = "category-1"
        });

        var result = await gateway.UpdateProductAsync(" product-1 ", CreateInput());

        Assert.Equal("product-updated", result.DidarProductId);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/api/product/save/product-1", request.Uri.AbsolutePath);
        Assert.Contains("apikey=secret", request.Uri.Query);
        Assert.Equal("product-1", request.Body.GetProperty("Product").GetProperty("Id").GetString());
        Assert.Equal("category-1", request.Body.GetProperty("Product").GetProperty("ProductCategoryId").GetString());
    }

    [Fact]
    public async Task UpdateProductAsync_appends_product_id_to_legacy_save_endpoint()
    {
        var handler = new RecordingHandler(JsonResponse("""
        {
          "Response": {
            "Id": "product-updated"
          }
        }
        """));
        var gateway = CreateGateway(handler, new DidarApiOptions
        {
            ApiKey = "secret",
            RateLimitPerMinute = 0,
            RetryCount = 0,
            ProductUpdateEndpoint = "api/product/save"
        });

        await gateway.UpdateProductAsync(" product-1 ", CreateInput());

        var request = Assert.Single(handler.Requests);
        Assert.Equal("/api/product/save/product-1", request.Uri.AbsolutePath);
        Assert.Equal("product-1", request.Body.GetProperty("Product").GetProperty("Id").GetString());
        Assert.False(request.Body.GetProperty("Product").TryGetProperty("ProductCategoryId", out _));
    }

    private static DidarProductGateway CreateGateway(
        RecordingHandler handler,
        DidarApiOptions? options = null)
    {
        options ??= new DidarApiOptions
        {
            ApiKey = "secret",
            RateLimitPerMinute = 0,
            RetryCount = 0,
            ProductSearchEndpoint = "api/product/search",
            ProductSaveEndpoint = "api/product/save",
            ProductUpdateEndpoint = "api/product/save",
            DefaultProductCategoryId = "category-1"
        };

        return new DidarProductGateway(
            new TestHttpClientFactory(new HttpClient(handler) { BaseAddress = new Uri("https://didar.test/") }),
            Options.Create(options),
            NullLogger<DidarProductGateway>.Instance);
    }

    private static DidarProductSyncInput CreateInput()
    {
        return new DidarProductSyncInput
        {
            ProviderProductId = "sepidar-1",
            Code = "sku-1",
            Title = "Test product",
            Description = "Description",
            IsActive = true,
            StockQuantity = 12.5m,
            RegularPrice = 1000m,
            UnitTitle = "Unit",
            CategoryTitle = "Category",
            ImageUrl = "https://example.test/image.jpg",
            Weight = 2.5m,
            RawVersionHash = "hash-1"
        };
    }

    private static HttpResponseMessage JsonResponse(string json)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
    }

    private sealed class TestHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class RecordingHandler(params HttpResponseMessage[] responses) : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> _responses = new(responses);

        public List<RecordedRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var content = request.Content is null
                ? "{}"
                : await request.Content.ReadAsStringAsync(cancellationToken);

            Requests.Add(new RecordedRequest(
                request.Method,
                request.RequestUri ?? new Uri("/", UriKind.Relative),
                request.Headers.Select(header => header.Key).ToHashSet(StringComparer.OrdinalIgnoreCase),
                JsonDocument.Parse(content).RootElement.Clone()));

            return _responses.Dequeue();
        }
    }

    private sealed record RecordedRequest(
        HttpMethod Method,
        Uri Uri,
        IReadOnlySet<string> Headers,
        JsonElement Body);
}
