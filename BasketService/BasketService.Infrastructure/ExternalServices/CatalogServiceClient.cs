using System.Text.Json;
using BasketService.Domain.Ports;
using HttpClientRestExtension.Abstractions;
using HttpClientRestExtension.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;

namespace BasketService.Infrastructure.ExternalServices;

internal sealed class CatalogServiceClient : ICatalogService
{
    private readonly IHttpRestClient _client;
    private readonly ILogger<CatalogServiceClient> _logger;
    private readonly CatalogServiceOptions _options;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public CatalogServiceClient(
        IHttpRestClient client,
        IOptions<CatalogServiceOptions> options,
        ILogger<CatalogServiceClient> logger)
    {
        _client = client;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<ResolvedPrice>> ResolvePricesAsync(
        IReadOnlyCollection<PriceRequest> items,
        CancellationToken cancellationToken)
    {
        if (items.Count == 0)
        {
            return Array.Empty<ResolvedPrice>();
        }

        try
        {
            var payload = new
            {
                Items = items.Select(i => new
                {
                    SaleTypeId = i.SaleTypeId,
                    ItemId = i.ItemId,
                    UnitId = i.UnitId
                }).ToArray()
            };

            var url = $"{_options.BaseUrl}/v1/api/Price/ResolveBatch";
            var response = await SendWithPolicyAsync(
                ct => _client.PostAsync(url, payload, ct: ct),
                "ResolvePrices",
                cancellationToken).ConfigureAwait(false);

            var result = JsonSerializer.Deserialize<List<ResolvedPriceResponse>>(response, JsonOptions);
            if (result is null)
            {
                return Array.Empty<ResolvedPrice>();
            }

            return result.Select(r => new ResolvedPrice(
                r.SaleTypeId,
                r.ItemId,
                r.UnitId,
                r.CurrencyId,
                r.Fee,
                r.Found)).ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to resolve prices from CatalogService");
            return Array.Empty<ResolvedPrice>();
        }
    }

    public async Task<IReadOnlyCollection<StockAvailability>> CheckAvailabilityAsync(
        IReadOnlyCollection<StockRequest> items,
        CancellationToken cancellationToken)
    {
        if (items.Count == 0)
        {
            return Array.Empty<StockAvailability>();
        }

        try
        {
            var payload = new
            {
                Items = items.Select(i => new
                {
                    ItemId = i.ItemId,
                    UnitId = i.UnitId,
                    Quantity = i.Quantity
                }).ToArray()
            };

            var url = $"{_options.BaseUrl}/v1/api/Stock/CheckAvailabilityBatch";
            var response = await SendWithPolicyAsync(
                ct => _client.PostAsync(url, payload, ct: ct),
                "CheckAvailability",
                cancellationToken).ConfigureAwait(false);

            var result = JsonSerializer.Deserialize<List<StockAvailabilityResponse>>(response, JsonOptions);
            if (result is null)
            {
                return Array.Empty<StockAvailability>();
            }

            return result.Select(r => new StockAvailability(
                r.ItemId,
                r.UnitId,
                r.Quantity,
                r.Available,
                r.AvailableQuantity)).ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check stock availability from CatalogService");
            return Array.Empty<StockAvailability>();
        }
    }

    public async Task<ProductInfo?> GetProductAsync(string productId, CancellationToken cancellationToken)
    {
        try
        {
            var url = $"{_options.BaseUrl}/v1/api/Product/{productId}";
            var response = await SendWithPolicyAsync(
                ct => _client.GetAsync(url, ct: ct),
                "GetProduct",
                cancellationToken).ConfigureAwait(false);

            var result = JsonSerializer.Deserialize<ProductResponse>(response, JsonOptions);
            if (result is null)
            {
                return null;
            }

            return new ProductInfo(
                result.Id,
                result.Title,
                result.Code,
                result.MinPrice,
                result.Stock,
                result.CurrencyId,
                result.TaxRate,
                result.Media?.FirstOrDefault()?.Url);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to get product {ProductId} from CatalogService", productId);
            return null;
        }
    }

    public async Task<CheckoutValidationResult> ValidateCheckoutAsync(
        IReadOnlyCollection<CheckoutItemRequest> items,
        CancellationToken cancellationToken)
    {
        if (items.Count == 0)
        {
            return new CheckoutValidationResult(true, Array.Empty<CheckoutItemResult>(), Array.Empty<string>());
        }

        try
        {
            var payload = new
            {
                Items = items.Select(i => new
                {
                    ItemId = i.ItemId,
                    RequestedQty = i.RequestedQty,
                    SaleTypeId = i.SaleTypeId,
                    UnitId = i.UnitId
                }).ToArray()
            };

            var url = $"{_options.BaseUrl}/v1/api/Catalog/CheckoutValidate";
            var response = await SendWithPolicyAsync(
                ct => _client.PostAsync(url, payload, ct: ct),
                "ValidateCheckout",
                cancellationToken).ConfigureAwait(false);

            var result = JsonSerializer.Deserialize<CheckoutValidationResponse>(response, JsonOptions);
            if (result is null)
            {
                return new CheckoutValidationResult(false, Array.Empty<CheckoutItemResult>(), new[] { "Invalid response from CatalogService" });
            }

            var checkoutItems = result.Items.Select(i => new CheckoutItemResult(
                i.ItemId,
                i.StockId,
                i.RequestedQty,
                i.AvailableQty,
                i.UnitPrice,
                i.TaxRate,
                i.TaxAmount,
                i.TotalPrice,
                i.IsAvailable,
                i.CurrencyId)).ToArray();

            return new CheckoutValidationResult(result.IsValid, checkoutItems, result.Errors);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to validate checkout from CatalogService");
            return new CheckoutValidationResult(false, Array.Empty<CheckoutItemResult>(), new[] { "Failed to communicate with CatalogService" });
        }
    }

    private async Task<string> SendWithPolicyAsync(
        Func<CancellationToken, Task<string>> send,
        string operation,
        CancellationToken cancellationToken)
    {
        var attempts = Math.Max(1, _options.RetryCount + 1);
        Exception? lastException = null;

        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, _options.TimeoutSeconds)));

            try
            {
                return await send(timeoutCts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                lastException = ex;
                _logger.LogWarning(
                    "CatalogService {Operation} timed out on attempt {Attempt}/{Attempts}.",
                    operation,
                    attempt,
                    attempts);
            }
            catch (HttpRequestFailedException ex) when (IsTransientStatus(ex.StatusCodeValue) && attempt < attempts)
            {
                lastException = ex;
                _logger.LogWarning(ex,
                    "CatalogService {Operation} transient status {StatusCode} on attempt {Attempt}/{Attempts}. Retrying.",
                    operation,
                    ex.StatusCodeValue,
                    attempt,
                    attempts);
            }

            if (attempt < attempts && _options.RetryBaseDelayMilliseconds > 0)
            {
                await Task.Delay(_options.RetryBaseDelayMilliseconds, cancellationToken).ConfigureAwait(false);
            }
        }

        throw lastException ?? new TimeoutException($"CatalogService operation '{operation}' timed out.");
    }

    private static bool IsTransientStatus(HttpStatusCode statusCode)
    {
        var code = (int)statusCode;
        return code == 408 || code == 429 || code >= 500;
    }

    private sealed record ResolvedPriceResponse(
        string SaleTypeId,
        string ItemId,
        string? UnitId,
        string? CurrencyId,
        decimal? Fee,
        bool Found);

    private sealed record StockAvailabilityResponse(
        string ItemId,
        string? UnitId,
        decimal Quantity,
        bool Available,
        decimal? AvailableQuantity);

    private sealed record ProductResponse(
        string Id,
        string Title,
        string? Code,
        decimal? MinPrice,
        decimal? Stock,
        string? CurrencyId,
        decimal? TaxRate,
        IReadOnlyCollection<ProductMediaResponse>? Media);

    private sealed record ProductMediaResponse(string Url);

    private sealed record CheckoutValidationResponse(
        bool IsValid,
        List<CheckoutValidationItemResponse> Items,
        List<string> Errors);

    private sealed record CheckoutValidationItemResponse(
        Guid ItemId,
        string? StockId,
        int RequestedQty,
        int AvailableQty,
        decimal UnitPrice,
        decimal TaxRate,
        decimal TaxAmount,
        decimal TotalPrice,
        bool IsAvailable,
        string? CurrencyId);
}

public sealed class CatalogServiceOptions
{
    public const string SectionName = "CatalogService";
    public string BaseUrl { get; set; } = "http://catalog-service:5256";
    public int TimeoutSeconds { get; set; } = 30;
    public int RetryCount { get; set; } = 3;
    public int RetryBaseDelayMilliseconds { get; set; } = 500;
}
