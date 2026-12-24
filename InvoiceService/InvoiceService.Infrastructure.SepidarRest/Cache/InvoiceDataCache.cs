using System.Text.Json;
using BusinessIdExtension.Abstractions;
using BusinessIdExtension.Core;
using CacheExtension.Abstractions;
using ErrorHandling.Core.Exceptions;
using HttpClientRestExtension.Core;
using InvoiceService.Domain.Entities;
using InvoiceService.Infrastructure.Sepidar;
using InvoiceService.Infrastructure.Sepidar.Models;
using ProviderPolicyExtension.Core.EntityNames;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InvoiceService.Infrastructure.SepidarRest.Cache;

public sealed class InvoiceDataCache
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    
    private readonly ICacheSnapshotService _snapshot;
    private readonly ICacheService _cache;
    private readonly SepidarClient _client;
    private readonly ILogger<InvoiceDataCache> _logger;
    private readonly IBusinessIdEncoder _bid;
    private readonly TimeSpan _ttl;
    private readonly TimeSpan _snapshotTtl;

    public InvoiceDataCache(
        ICacheSnapshotService snapshot,
        ICacheService cache,
        SepidarClient client,
        IOptions<SepidarOptions> options,
        IBusinessIdEncoder bid,
        ILogger<InvoiceDataCache> logger)
    {
        _snapshot = snapshot;
        _cache = cache;
        _client = client;
        _logger = logger;
        _bid = bid;

        var cacheOptions = options.Value.Cache ?? new SepidarCacheOptions();
        var t = Math.Max(cacheOptions.InvoicesMinutes, 1);
        var st = Math.Max(Math.Max(cacheOptions.InvoicesSnapshotMinutes, cacheOptions.InvoicesMinutes), 1);
        _ttl = TimeSpan.FromMinutes(t);
        _snapshotTtl = TimeSpan.FromMinutes(st);
    }

    public Task<IReadOnlyCollection<Invoice>> GetInvoicesAsync(CancellationToken cancellationToken)
        => _snapshot.GetOrFetchAsync(BuildRequest(), cancellationToken);

    /// <summary>
    /// Gets invoices from cache without triggering a fetch if cache is empty.
    /// Returns empty collection if cache is not available.
    /// This is useful for operations that should not block on slow external API calls.
    /// </summary>
    public async Task<IReadOnlyCollection<Invoice>> GetCachedInvoicesAsync(CancellationToken cancellationToken)
    {
        // Try primary cache first
        var cached = await _cache.GetAsync<IReadOnlyCollection<Invoice>>(InvoiceCacheKeys.Invoices, cancellationToken).ConfigureAwait(false);
        if (cached is not null)
        {
            return cached;
        }

        // Fallback to snapshot without triggering refresh
        var snapshot = await _cache.GetAsync<IReadOnlyCollection<Invoice>>(InvoiceCacheKeys.InvoicesSnapshot, cancellationToken).ConfigureAwait(false);
        if (snapshot is not null)
        {
            _logger.LogDebug("Using snapshot cache for invoices (primary cache empty)");
            return snapshot;
        }

        _logger.LogDebug("No cached invoices available (neither primary nor snapshot)");
        return Array.Empty<Invoice>();
    }

    public async Task RefreshInvoicesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var invoices = await _snapshot.RefreshAsync(BuildRequest(), cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Invoice cache refreshed with {Count} entries", invoices.Count);
        }
        catch (ExternalServiceException ex)
        {
            _logger.LogWarning(ex, "Skipping invoices cache refresh; serving snapshot");
        }
    }

    public async Task UpsertInvoicesAsync(
        IReadOnlyCollection<Invoice> invoices,
        CancellationToken cancellationToken)
    {
        if (invoices.Count == 0)
        {
            return;
        }

        var cached = await GetCachedInvoicesAsync(cancellationToken).ConfigureAwait(false);
        var byId = cached
            .Where(invoice => !string.IsNullOrWhiteSpace(invoice.Id))
            .ToDictionary(invoice => invoice.Id, StringComparer.OrdinalIgnoreCase);

        foreach (var invoice in invoices)
        {
            byId[invoice.Id] = invoice;
        }

        var updated = byId.Values
            .OrderByDescending(invoice => invoice.Date ?? DateTime.MinValue)
            .ThenByDescending(invoice => invoice.Number ?? 0)
            .ToArray();

        await SetInvoiceCachesAsync(updated, cancellationToken).ConfigureAwait(false);
    }

    public async Task SetPaidStateAsync(
        string invoiceId,
        bool isPaid,
        CancellationToken cancellationToken)
    {
        var cached = await GetCachedInvoicesAsync(cancellationToken).ConfigureAwait(false);
        var invoice = cached.FirstOrDefault(item =>
            string.Equals(item.Id, invoiceId, StringComparison.OrdinalIgnoreCase));
        if (invoice is null)
        {
            return;
        }

        invoice.IsPaid = isPaid;
        await SetInvoiceCachesAsync(cached, cancellationToken).ConfigureAwait(false);
    }

    private async Task SetInvoiceCachesAsync(
        IReadOnlyCollection<Invoice> invoices,
        CancellationToken cancellationToken)
    {
        await _cache.SetAsync(InvoiceCacheKeys.Invoices, invoices, _ttl, cancellationToken).ConfigureAwait(false);
        await _cache.SetAsync(
            InvoiceCacheKeys.InvoicesSnapshot,
            invoices,
            _snapshotTtl,
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Fetches a single invoice directly from Sepidar API (bypassing list cache).
    /// This method provides complete invoice data including Items.
    /// Similar to CustomerService.GetCustomerByProviderIdAsync pattern.
    /// </summary>
    public async Task<Invoice?> GetInvoiceByProviderIdAsync(int providerId, CancellationToken cancellationToken)
    {
        string? raw = null;
        try
        {
            raw = await _client.GetAsync($"/v1/api/Invoices/{providerId}", cancellationToken: cancellationToken).ConfigureAwait(false);
            var model = JsonSerializer.Deserialize<SepidarInvoiceModel>(raw, JsonOptions);
            
            if (model is null)
            {
                return null;
            }

            return Map(model);
        }
        catch (HttpRequestFailedException httpEx)
        {
            _logger.LogError(httpEx, "Failed to fetch invoice {InvoiceId} from Sepidar. Payload: {Snippet}", providerId, Slice(raw ?? httpEx.ResponseBody));
            throw new ExternalServiceException($"Failed to fetch invoice {providerId} from Sepidar.", innerException: httpEx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch invoice {InvoiceId} from Sepidar. Payload: {Snippet}", providerId, Slice(raw));
            throw new ExternalServiceException($"Failed to fetch invoice {providerId} from Sepidar.", innerException: ex);
        }
    }

    private SnapshotCacheRequest<IReadOnlyCollection<Invoice>> BuildRequest()
        => new()
        {
            PrimaryKey = InvoiceCacheKeys.Invoices,
            SnapshotKey = InvoiceCacheKeys.InvoicesSnapshot,
            PrimaryTtl = _ttl,
            SnapshotTtl = _snapshotTtl,
            ResourceName = "invoices",
            Fetch = FetchAsync
        };

    /// <summary>
    /// Fetches list of invoices from Sepidar.
    /// Note: List API does not return invoice items. Items are fetched on-demand via GetInvoiceByProviderIdAsync.
    /// </summary>
    private async Task<IReadOnlyCollection<Invoice>> FetchAsync(CancellationToken cancellationToken)
    {
        string? raw = null;
        try
        {
            raw = await _client.GetAsync("/v1/api/Invoices", cancellationToken: cancellationToken).ConfigureAwait(false);
            var models = JsonSerializer.Deserialize<List<SepidarInvoiceModel>>(raw, JsonOptions) 
                ?? new List<SepidarInvoiceModel>();

            _logger.LogInformation("Fetched {Count} invoices from Sepidar", models.Count);

            return models.Select(Map).ToArray();
        }
        catch (HttpRequestFailedException httpEx)
        {
            _logger.LogError(httpEx, "Failed to fetch invoices from Sepidar. Payload: {Snippet}", Slice(raw ?? httpEx.ResponseBody));
            throw new ExternalServiceException("Failed to fetch invoices from Sepidar.", innerException: httpEx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch invoices from Sepidar. Payload: {Snippet}", Slice(raw));
            throw new ExternalServiceException("Failed to fetch invoices from Sepidar.", innerException: ex);
        }
    }

    private Invoice Map(SepidarInvoiceModel model)
    {
        var items = model.InvoiceItems?.Select(MapItem).ToArray() ?? Array.Empty<InvoiceItem>();
        var providerId = model.InvoiceId ?? 0;
        var idStr = _bid.ToBusinessId(SepidarEntityNames.Invoice, providerId);

        return new Invoice
        {
            Id = idStr,
            Number = model.Number,
            Date = model.Date,
            QuotationId = model.QuotationRef.ToBusinessId(_bid, SepidarEntityNames.Quotation),
            OrderId = model.OrderRef.ToBusinessId(_bid, SepidarEntityNames.Quotation),
            CustomerId = model.CustomerRef.ToBusinessId(_bid, SepidarEntityNames.Customer),
            CurrencyId = model.CurrencyRef.ToBusinessId(_bid, SepidarEntityNames.Currency),
            Rate = model.Rate,
            SaleTypeId = model.SaleTypeRef.ToBusinessId(_bid, SepidarEntityNames.SaleType),
            AddressId = model.AddressRef.ToBusinessId(_bid, SepidarEntityNames.Address),
            Price = model.Price,
            Tax = model.Tax,
            Duty = model.Duty,
            Discount = model.Discount,
            Addition = model.Addition,
            NetPrice = model.NetPrice,
            IsPaid = false,
            StatusCode = 0,
            Items = items
        };
    }

    private InvoiceItem MapItem(SepidarInvoiceItemModel item)
    {
        var id = item.InvoiceItemID.HasValue
            ? _bid.ToBusinessId(SepidarEntityNames.InvoiceItem, item.InvoiceItemID.Value)
            : Guid.NewGuid().ToString();

        return new InvoiceItem
        {
            Id = id,
            ItemId = item.ItemRef.ToBusinessId(_bid, SepidarEntityNames.Item),
            ItemTitle = item.ItemTitle,
            TracingId = item.TracingRef.ToBusinessId(_bid, SepidarEntityNames.Tracing),
            StockId = item.StockRef.ToBusinessId(_bid, SepidarEntityNames.Stock),
            Quantity = item.Quantity ?? 0,
            SecondaryQuantity = item.SecondaryQuantity,
            Fee = item.Fee ?? 0,
            Price = item.Price ?? 0,
            Discount = item.Discount ?? 0,
            Tax = item.Tax,
            Duty = item.Duty,
            Addition = item.Addition,
            NetPrice = item.NetPrice ?? 0,
            DiscountInvoiceItemRef = item.DiscountInvoiceItemRef,
            ProductPackRef = item.ProductPackRef
        };
    }

    private static string Slice(string? value, int maxLength = 512)
        => string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : (value.Length <= maxLength ? value : value[..maxLength]);
}
