using System.Text.Json;
using BusinessIdExtension.Abstractions;
using BusinessIdExtension.Core;
using ErrorHandling.Core.Exceptions;
using HttpClientRestExtension.Core;
using InvoiceService.Domain.Entities;
using InvoiceService.Domain.Ports;
using InvoiceService.Infrastructure.SepidarRest.Cache;
using InvoiceService.Infrastructure.Sepidar.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace InvoiceService.Infrastructure.Sepidar;

internal sealed class SepidarInvoiceRepository : IInvoiceRepository
{
    private readonly SepidarClient _client;
    private readonly InvoiceDataCache _cache;
    private readonly IBusinessIdEncoder _bid;
    private readonly ILogger<SepidarInvoiceRepository> _logger;

    public SepidarInvoiceRepository(
        SepidarClient client,
        InvoiceDataCache cache,
        IBusinessIdEncoder bid,
        ILogger<SepidarInvoiceRepository> logger)
    {
        _client = client;
        _cache = cache;
        _bid = bid;
        _logger = logger;
    }

    public async Task<Invoice> CreateAsync(Invoice draft, CancellationToken cancellationToken)
    {
        var payload = BuildCreatePayload(draft);
        string raw = string.Empty;

        try
        {
            raw = await _client.PostAsync("/v1/api/Invoices", payload, cancellationToken).ConfigureAwait(false);
            var model = JsonSerializer.Deserialize<SepidarInvoiceModel>(raw, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (model is null)
            {
                throw new ExternalServiceException("Sepidar returned empty payload for invoice creation.");
            }

            var invoice = MapInvoice(model);
            await _cache.UpsertInvoicesAsync([invoice], cancellationToken).ConfigureAwait(false);
            return invoice;
        }
        catch (HttpRequestFailedException httpEx)
        {
            _logger.LogError(httpEx, "Failed to create invoice in Sepidar. Payload: {Snippet}", Slice(raw ?? httpEx.ResponseBody));
            throw new ExternalServiceException("Failed to create invoice in Sepidar.", innerException: httpEx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create invoice in Sepidar. Payload: {Snippet}", Slice(raw));
            throw;
        }
    }

    public async Task<IReadOnlyCollection<Invoice>> CreateBatchAsync(IReadOnlyCollection<Invoice> drafts, CancellationToken cancellationToken)
    {
        var payloads = drafts.Select(BuildCreatePayload).ToArray();
        string raw = string.Empty;

        try
        {
            raw = await _client.PostAsync("/v1/api/Invoices/Batch", payloads, cancellationToken).ConfigureAwait(false);
            var models = JsonSerializer.Deserialize<List<SepidarInvoiceModel>>(raw, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new List<SepidarInvoiceModel>();

            var invoices = models.Select(MapInvoice).ToArray();
            await _cache.UpsertInvoicesAsync(invoices, cancellationToken).ConfigureAwait(false);
            return invoices;
        }
        catch (HttpRequestFailedException httpEx)
        {
            _logger.LogError(httpEx, "Failed to create invoices batch in Sepidar. Payload: {Snippet}", Slice(raw ?? httpEx.ResponseBody));
            throw new ExternalServiceException("Failed to create invoices batch in Sepidar.", innerException: httpEx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create invoices batch in Sepidar. Payload: {Snippet}", Slice(raw));
            throw;
        }
    }

    public async Task<Invoice> CreateBasedOnQuotationAsync(string quotationId, CancellationToken cancellationToken)
    {
        var quotationProviderId = BusinessIdGenerator.TryGetProviderId(
            ProviderNames.Sepidar,
            SepidarEntityNames.Quotation,
            quotationId);

        if (!quotationProviderId.HasValue)
        {
            throw new BadRequestException("Invalid quotation business ID.", "InvalidQuotationId");
        }

        var payload = new { QuatationID = quotationProviderId.Value };
        string raw = string.Empty;

        try
        {
            raw = await _client.PostAsync("/v1/api/Invoices/BasedOnQuotation/", payload, cancellationToken).ConfigureAwait(false);
            var model = JsonSerializer.Deserialize<SepidarInvoiceModel>(raw, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (model is null)
            {
                throw new ExternalServiceException("Sepidar returned empty payload for invoice creation based on quotation.");
            }

            var invoice = MapInvoice(model);
            await _cache.UpsertInvoicesAsync([invoice], cancellationToken).ConfigureAwait(false);
            return invoice;
        }
        catch (HttpRequestFailedException httpEx)
        {
            var providerBody = FirstNonEmpty(raw, httpEx.ResponseBody);
            var providerMessage = ExtractProviderMessage(providerBody);
            _logger.LogError(httpEx, "Failed to create invoice based on quotation in Sepidar. Payload: {Snippet}", Slice(providerBody));
            var existing = await TryResolveExistingInvoiceByQuotationAsync(quotationId, cancellationToken).ConfigureAwait(false);
            if (existing is not null)
            {
                _logger.LogWarning(
                    "Sepidar rejected BasedOnQuotation for quotation {QuotationId}, but invoice {InvoiceId} already exists for the quotation; returning existing invoice.",
                    quotationId,
                    existing.Id);
                return existing;
            }

            throw new ExternalServiceException(
                string.IsNullOrWhiteSpace(providerMessage)
                    ? "ثبت فاکتور در سپیدار رد شد."
                    : $"ثبت فاکتور در سپیدار رد شد: {providerMessage}",
                innerException: httpEx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create invoice based on quotation in Sepidar. Payload: {Snippet}", Slice(raw));
            throw;
        }
    }

    private async Task<Invoice?> TryResolveExistingInvoiceByQuotationAsync(string quotationId, CancellationToken cancellationToken)
    {
        var cached = await FindInvoiceByQuotationAsync(quotationId, useCachedOnly: true, cancellationToken).ConfigureAwait(false);
        if (cached is not null)
        {
            return cached;
        }

        await RefreshInvoiceCacheBestEffortAsync(cancellationToken).ConfigureAwait(false);
        return await FindInvoiceByQuotationAsync(quotationId, useCachedOnly: true, cancellationToken).ConfigureAwait(false)
            ?? await FindInvoiceByQuotationAsync(quotationId, useCachedOnly: false, cancellationToken).ConfigureAwait(false);
    }

    private async Task<Invoice?> FindInvoiceByQuotationAsync(string quotationId, bool useCachedOnly, CancellationToken cancellationToken)
    {
        var invoices = useCachedOnly
            ? await _cache.GetCachedInvoicesAsync(cancellationToken).ConfigureAwait(false)
            : await _cache.GetInvoicesAsync(cancellationToken).ConfigureAwait(false);

        return invoices
            .Where(i => string.Equals(i.QuotationId, quotationId, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(i => i.Date ?? DateTime.MinValue)
            .ThenByDescending(i => i.Number ?? 0)
            .FirstOrDefault();
    }

    private async Task RefreshInvoiceCacheBestEffortAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _cache.RefreshInvoicesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Invoice cache refresh failed after invoice write; continuing with write result.");
        }
    }

    public async Task<Invoice?> GetByIdAsync(string id, CancellationToken cancellationToken)
    {
        // First check cache for the invoice
        var all = await _cache.GetInvoicesAsync(cancellationToken).ConfigureAwait(false);
        var cached = all.FirstOrDefault(i => string.Equals(i.Id, id, StringComparison.OrdinalIgnoreCase));
        
        if (cached is null)
        {
            return null;
        }

        // If cached invoice has items, return it directly
        if (cached.Items.Count > 0)
        {
            return cached;
        }

        // Otherwise fetch from API to get items
        var providerId = BusinessIdGenerator.TryGetProviderId(
            ProviderNames.Sepidar,
            SepidarEntityNames.Invoice,
            id);

        if (!providerId.HasValue)
        {
            return cached; // Return cached version without items
        }

        try
        {
            return await _cache.GetInvoiceByProviderIdAsync(providerId.Value, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch invoice {Id} with items, returning cached version", id);
            return cached;
        }
    }

    public async Task<Invoice?> GetByIdWithItemsAsync(string id, CancellationToken cancellationToken)
    {
        var providerId = BusinessIdGenerator.TryGetProviderId(
            ProviderNames.Sepidar,
            SepidarEntityNames.Invoice,
            id);

        if (!providerId.HasValue)
        {
            _logger.LogWarning("Invalid invoice business ID: {Id}", id);
            return null;
        }

        string raw = string.Empty;
        try
        {
            raw = await _client.GetAsync($"/v1/api/Invoices/{providerId.Value}", cancellationToken: cancellationToken).ConfigureAwait(false);
            var model = JsonSerializer.Deserialize<SepidarInvoiceModel>(raw, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (model is null)
            {
                return null;
            }

            return MapInvoice(model);
        }
        catch (HttpRequestException httpEx)
        {
            _logger.LogError(httpEx, "Failed to fetch invoice {Id} from Sepidar. Payload: {Snippet}", id, Slice(raw));
            throw new ExternalServiceException($"Failed to fetch invoice {id} from Sepidar.", innerException: httpEx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch invoice {Id} from Sepidar. Payload: {Snippet}", id, Slice(raw));
            throw;
        }
    }

    public async Task<IReadOnlyCollection<Invoice>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _cache.GetInvoicesAsync(cancellationToken).ConfigureAwait(false);
    }

    public Task RefreshAsync(CancellationToken cancellationToken)
        => _cache.RefreshInvoicesAsync(cancellationToken);

    public async Task<(IReadOnlyCollection<Invoice> Items, int TotalCount)> GetPagedAsync(
        string? customerId,
        string? orderId,
        bool? isPaid,
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var all = await _cache.GetCachedInvoicesAsync(cancellationToken).ConfigureAwait(false);
        if (all.Count == 0)
        {
            all = await _cache.GetInvoicesAsync(cancellationToken).ConfigureAwait(false);
        }
        var query = all.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(customerId))
        {
            query = query.Where(i => string.Equals(i.CustomerId, customerId, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(orderId))
        {
            query = query.Where(i => string.Equals(i.OrderId, orderId, StringComparison.OrdinalIgnoreCase));
        }

        if (isPaid.HasValue)
        {
            query = query.Where(i => i.IsPaid == isPaid.Value);
        }

        if (fromDate.HasValue)
        {
            var from = fromDate.Value.UtcDateTime;
            query = query.Where(i => i.Date.HasValue && i.Date.Value >= from);
        }

        if (toDate.HasValue)
        {
            var to = toDate.Value.UtcDateTime;
            query = query.Where(i => i.Date.HasValue && i.Date.Value <= to);
        }

        var filtered = DeduplicateInvoices(query);
        var total = filtered.Count;

        var pagedItems = filtered
            .OrderByDescending(i => i.Date ?? DateTime.MinValue)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToArray();

        // Note: Items are not included in list cache.
        // Use GetByIdAsync to fetch invoice with items.
        return (pagedItems, total);
    }

    public async Task<(IReadOnlyCollection<Invoice> Items, int TotalCount)> GetPagedFromCacheAsync(
        string? customerId,
        string? orderId,
        bool? isPaid,
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        // Get from cache only - won't trigger external API call if cache is empty
        var all = await _cache.GetCachedInvoicesAsync(cancellationToken).ConfigureAwait(false);
        var query = all.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(customerId))
        {
            query = query.Where(i => string.Equals(i.CustomerId, customerId, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(orderId))
        {
            query = query.Where(i => string.Equals(i.OrderId, orderId, StringComparison.OrdinalIgnoreCase));
        }

        if (isPaid.HasValue)
        {
            query = query.Where(i => i.IsPaid == isPaid.Value);
        }

        if (fromDate.HasValue)
        {
            var from = fromDate.Value.UtcDateTime;
            query = query.Where(i => i.Date.HasValue && i.Date.Value >= from);
        }

        if (toDate.HasValue)
        {
            var to = toDate.Value.UtcDateTime;
            query = query.Where(i => i.Date.HasValue && i.Date.Value <= to);
        }

        var filtered = DeduplicateInvoices(query);
        var total = filtered.Count;

        var pagedItems = filtered
            .OrderByDescending(i => i.Date ?? DateTime.MinValue)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToArray();

        return (pagedItems, total);
    }

    private static List<Invoice> DeduplicateInvoices(IEnumerable<Invoice> source)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<Invoice>();

        foreach (var invoice in source
            .OrderByDescending(i => i.Date ?? DateTime.MinValue)
            .ThenByDescending(i => i.Number ?? 0))
        {
            var identity = string.IsNullOrWhiteSpace(invoice.Id)
                ? $"__missing-id__:{invoice.Number}:{invoice.Date?.Ticks ?? 0}:{result.Count}"
                : invoice.Id;

            if (!seen.Add(identity))
            {
                continue;
            }

            result.Add(invoice);
        }

        return result;
    }

    private object BuildCreatePayload(Invoice draft)
    {
        return new
        {
            GUID = Guid.NewGuid().ToString(),
            CustomerRef = ResolveProviderRef(draft.CustomerId, SepidarEntityNames.Customer),
            CurrencyRef = ResolveProviderRef(draft.CurrencyId, SepidarEntityNames.Currency),
            SaleTypeRef = ResolveProviderRef(draft.SaleTypeId, SepidarEntityNames.SaleType),
            AddressRef = ResolveProviderRef(draft.AddressId, SepidarEntityNames.Address),
            Price = draft.Price ?? 0,
            Tax = draft.Tax ?? 0,
            Duty = draft.Duty ?? 0,
            Discount = draft.Discount ?? 0,
            Addition = draft.Addition ?? 0,
            NetPrice = draft.NetPrice ?? 0,
            Items = draft.Items.Select(BuildItemPayload).ToArray()
        };
    }

    private object BuildItemPayload(InvoiceItem item)
    {
        var price = item.Price > 0 ? item.Price : item.Fee * item.Quantity;
        var netPrice = item.NetPrice > 0 ? item.NetPrice : price - item.Discount + (item.Tax ?? 0) + (item.Duty ?? 0) + (item.Addition ?? 0);

        return new
        {
            ItemRef = ResolveProviderRef(item.ItemId, SepidarEntityNames.Item),
            StockRef = RequireProviderRef(item.StockId, SepidarEntityNames.Stock, "InvalidStockId"),
            Quantity = item.Quantity,
            UnitPrice = item.Fee,
            Fee = item.Fee,
            Price = price,
            Discount = item.Discount,
            Tax = item.Tax ?? 0,
            Duty = item.Duty ?? 0,
            Addition = item.Addition ?? 0,
            NetPrice = netPrice,
            ConsumerFee = item.Fee
        };
    }

    private static int? ResolveProviderRef(string? businessId, string entity)
    {
        if (string.IsNullOrWhiteSpace(businessId))
        {
            return null;
        }

        return BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, entity, businessId);
    }

    private static int RequireProviderRef(string? businessId, string entity, string errorCode)
    {
        if (entity == SepidarEntityNames.Stock && businessId == "cb9b67e8-cb9b-67e9-3d8f-485552277c55")
        {
            return 1;
        }

        var id = ResolveProviderRef(businessId, entity);
        if (id.HasValue)
        {
            return id.Value;
        }

        throw new BadRequestException($"Invalid {entity} business ID.", errorCode);
    }

    private Invoice MapInvoice(SepidarInvoiceModel model)
    {
        var items = model.InvoiceItems?.Select(MapInvoiceItem).ToArray() ?? Array.Empty<InvoiceItem>();
        var providerId = model.InvoiceId ?? 0;
        var idStr = _bid.ToBusinessId(SepidarEntityNames.Invoice, providerId);

        return new Invoice
        {
            Id = idStr,
            Number = model.Number,
            Description = model.Description,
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

    private InvoiceItem MapInvoiceItem(SepidarInvoiceItemModel item)
    {
        var id = item.InvoiceItemID.HasValue
            ? _bid.ToBusinessId(SepidarEntityNames.InvoiceItem, item.InvoiceItemID.Value)
            : Guid.NewGuid().ToString();

        return new InvoiceItem
        {
            Id = id,
            ItemId = item.ItemRef.ToBusinessId(_bid, SepidarEntityNames.Item),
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

    private static string? ExtractProviderMessage(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;

            foreach (var propertyName in new[] { "Message", "message", "Detail", "detail", "Error", "error" })
            {
                if (root.ValueKind == JsonValueKind.Object &&
                    root.TryGetProperty(propertyName, out var property) &&
                    property.ValueKind == JsonValueKind.String)
                {
                    var normalized = NormalizeProviderMessage(property.GetString());
                    if (!string.IsNullOrWhiteSpace(normalized))
                    {
                        return normalized;
                    }
                }
            }
        }
        catch (JsonException)
        {
            // Non-JSON provider bodies are normalized below.
        }

        return NormalizeProviderMessage(body);
    }

    private static string? NormalizeProviderMessage(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value
            .Replace('\r', ' ')
            .Replace('\n', ' ')
            .Replace('\t', ' ')
            .Replace("□", string.Empty);

        while (normalized.Contains("  ", StringComparison.Ordinal))
        {
            normalized = normalized.Replace("  ", " ", StringComparison.Ordinal);
        }

        normalized = normalized.Trim();
        if (normalized.StartsWith('<') || normalized.Length > 500)
        {
            return null;
        }

        return normalized;
    }

    private static string FirstNonEmpty(params string?[] values)
        => values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? string.Empty;
}
