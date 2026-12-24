using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using DidarSyncService.Application.Contracts;
using DidarSyncService.Application.Options;
using DidarSyncService.Domain.Entities;
using DidarSyncService.Domain.Ports;
using DidarSyncService.Infrastructure.Didar.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DidarSyncService.Infrastructure.Didar;

internal sealed class DidarOrderSource(
    IHttpClientFactory httpClientFactory,
    ISyncCursorRepository cursorRepository,
    IOptions<DidarApiOptions> options,
    ILogger<DidarOrderSource> logger) : IDidarOrderSource
{
	private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
	private readonly ISyncCursorRepository _cursorRepository = cursorRepository;
	private readonly DidarApiOptions _options = options.Value;
	private readonly ILogger<DidarOrderSource> _logger = logger;
	private DateTimeOffset _lastRequestAt = DateTimeOffset.MinValue;
	private string? _invoiceBizDomainId;

	public async Task<IReadOnlyList<DidarOrderSyncInput>> FetchOrdersAsync(
	    DateTimeOffset? changedAfter,
	    IReadOnlyCollection<string>? statuses,
	    int? maxItems = null,
	    CancellationToken cancellationToken = default)
	{
		var resolvedChangedAfter = changedAfter ?? await GetCursorValueAsync(cancellationToken).ConfigureAwait(false);
		var resolvedStatuses = ResolveApprovedInvoiceStatuses(statuses);
		var effectiveMaxItems = maxItems.HasValue
		    ? Math.Clamp(maxItems.Value, 0, 500)
		    : (int?)null;
		if (effectiveMaxItems == 0)
		{
			return Array.Empty<DidarOrderSyncInput>();
		}

		var configuredPageSize = Math.Clamp(_options.MaxPerPage, 1, 500);
		if (resolvedStatuses.Count == 0 && !_options.AllowAllOrderStatuses)
		{
			_logger.LogWarning("Didar invoice fetch is disabled because no approved invoice statuses are configured.");
			return Array.Empty<DidarOrderSyncInput>();
		}

		var from = 0;
		var orders = new List<DidarOrderSyncInput>();

		while (true)
		{
			var remaining = effectiveMaxItems.HasValue
			    ? effectiveMaxItems.Value - orders.Count
			    : configuredPageSize;
			if (remaining <= 0)
			{
				break;
			}

			var pageSize = Math.Min(configuredPageSize, remaining);
			var payload = DidarApiRequestBuilder.BuildSearchPayload(
			    _options,
			    from,
			    pageSize,
			    BuildInvoiceSearchCriteria());
			using var request = DidarApiRequestBuilder.CreateJsonPost(
			    _options,
			    ResolveEndpoint(_options.InvoiceSearchEndpoint, "api/invoice/search"),
			    payload,
			    JsonOptions);
			using var response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
			var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

			if (!response.IsSuccessStatusCode)
			{
				_logger.LogError(
				    "Didar invoice fetch returned {StatusCode}: {Body}",
				    (int)response.StatusCode,
				    Truncate(json));
				response.EnsureSuccessStatusCode();
			}

			var (fetchedItems, totalCount) = ParseOrderPageItems(json);
			var pageOrders = new List<DidarOrderDto>();
			foreach (var item in fetchedItems)
			{
				pageOrders.AddRange(ParseOrderDocuments(item));
				if (ShouldFetchDealInvoices(item))
				{
					pageOrders.AddRange(await FetchInvoicesForDealAsync(item, cancellationToken).ConfigureAwait(false));
				}
			}

			orders.AddRange(pageOrders
			    .Where(HasProducts)
			    .Where(o => IsAfterCursor(o, resolvedChangedAfter))
			    .Where(o => IsAllowedStatus(o.Status, resolvedStatuses, _options.AllowAllOrderStatuses))
			    .GroupBy(o => o.Id, StringComparer.OrdinalIgnoreCase)
			    .Select(group => Map(group.First())));

			from += fetchedItems.Count;
			if ((effectiveMaxItems.HasValue && orders.Count >= effectiveMaxItems.Value) ||
			    fetchedItems.Count == 0 ||
			    (totalCount.HasValue && from >= totalCount.Value) ||
			    fetchedItems.Count < pageSize)
			{
				break;
			}
		}

		return orders;
	}

	public async Task<IReadOnlyList<DidarOrderSyncInput>> FetchOrdersByIdsAsync(
	    IReadOnlyCollection<string> ids,
	    CancellationToken cancellationToken = default)
	{
		if (ids.Count == 0)
		{
			return Array.Empty<DidarOrderSyncInput>();
		}

		var resolvedStatuses = ResolveApprovedInvoiceStatuses(statuses: null);
		if (resolvedStatuses.Count == 0 && !_options.AllowAllOrderStatuses)
		{
			_logger.LogWarning("Didar invoice fetch by id is disabled because no approved invoice statuses are configured.");
			return Array.Empty<DidarOrderSyncInput>();
		}

		var orders = new List<DidarOrderSyncInput>();

		foreach (var id in ids.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase))
		{
			try
			{
				var order = await FetchInvoiceByIdAsync(id, parent: null, cancellationToken).ConfigureAwait(false);
				if (order is not null &&
				    HasProducts(order) &&
				    IsAllowedStatus(order.Status, resolvedStatuses, _options.AllowAllOrderStatuses))
				{
					orders.Add(Map(order));
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Didar invoice fetch by id failed for {InvoiceId}. Skipping invoice and continuing order sync.", id);
			}
		}

		return orders;
	}

	public Task AdvanceProcessedCursorAsync(
	    IReadOnlyCollection<DidarOrderSyncInput> processedOrders,
	    CancellationToken cancellationToken = default)
	{
		var cursorCandidates = processedOrders
		    .Select(o => o.UpdatedAt ?? o.CreatedAt)
		    .ToArray();

		return AdvanceCursorAsync(cursorCandidates, cancellationToken);
	}

	private async Task<DateTimeOffset?> GetCursorValueAsync(CancellationToken cancellationToken)
	{
		var cursor = await _cursorRepository.GetAsync(ResolveCursorName(), cancellationToken).ConfigureAwait(false);
		return cursor?.DateTimeValue;
	}

	private async Task AdvanceCursorAsync(IReadOnlyList<DateTimeOffset> cursorCandidates, CancellationToken cancellationToken)
	{
		var maxUpdatedAt = cursorCandidates.DefaultIfEmpty().Max();

		if (maxUpdatedAt == default)
		{
			return;
		}

		await _cursorRepository.UpsertAsync(new SyncCursor
		{
			Name = ResolveCursorName(),
			DateTimeValue = maxUpdatedAt
		}, cancellationToken).ConfigureAwait(false);
	}

	private static object BuildInvoiceSearchCriteria() => new Dictionary<string, object?>();

	private string BuildInvoiceGetPath(string id)
	{
		var routeId = Uri.EscapeDataString(id.Trim());
		var template = ResolveEndpoint(_options.InvoiceGetEndpoint, "api/invoice/get/{id}");

		return template.Replace("{id}", routeId, StringComparison.OrdinalIgnoreCase);
	}

	private async Task<IReadOnlyList<DidarOrderDto>> FetchInvoicesForDealAsync(
	    JsonElement deal,
	    CancellationToken cancellationToken)
	{
		var dealId = TryGetString(deal, "Id", "id", "DealId", "dealId");
		if (string.IsNullOrWhiteSpace(dealId))
		{
			return Array.Empty<DidarOrderDto>();
		}

		var bizDomainId = await ResolveInvoiceBizDomainIdAsync(cancellationToken).ConfigureAwait(false);
		if (string.IsNullOrWhiteSpace(bizDomainId))
		{
			_logger.LogWarning("Didar invoice list by deal is skipped because BizDomainId could not be resolved.");
			return Array.Empty<DidarOrderDto>();
		}

		var invoices = await FetchInvoicesForDealAsync(deal, dealId, bizDomainId, cancellationToken).ConfigureAwait(false);
		if (invoices.Count > 0 || string.IsNullOrWhiteSpace(_options.InvoiceBizDomainId))
		{
			return invoices;
		}

		var liveBizDomainId = await ResolveInvoiceBizDomainIdFromSellerInfoAsync(cancellationToken).ConfigureAwait(false);
		if (string.IsNullOrWhiteSpace(liveBizDomainId) ||
		    string.Equals(liveBizDomainId, bizDomainId, StringComparison.OrdinalIgnoreCase))
		{
			return invoices;
		}

		_logger.LogWarning(
			"Didar invoice list by deal returned no invoices for deal {DealId} using configured BizDomainId {ConfiguredBizDomainId}. Retrying with seller BizDomainId {SellerBizDomainId}.",
			dealId,
			bizDomainId,
			liveBizDomainId);

		_invoiceBizDomainId = liveBizDomainId;
		return await FetchInvoicesForDealAsync(deal, dealId, liveBizDomainId, cancellationToken).ConfigureAwait(false);
	}

	private async Task<IReadOnlyList<DidarOrderDto>> FetchInvoicesForDealAsync(
	    JsonElement deal,
	    string dealId,
	    string bizDomainId,
	    CancellationToken cancellationToken)
	{
		var invoices = new List<DidarOrderDto>();
		var from = 0;
		var pageSize = Math.Clamp(_options.MaxPerPage, 1, 500);

		while (true)
		{
			var payload = new Dictionary<string, object?>
			{
				["DealId"] = dealId,
				["BizDomainId"] = bizDomainId,
				["From"] = from,
				["Limit"] = pageSize
			};

			using var request = DidarApiRequestBuilder.CreateJsonPost(
			    _options,
			    ResolveEndpoint(_options.InvoiceListByDealEndpoint, "api/AccountingInvoice/GetListByDealId"),
			    payload,
			    JsonOptions);
			using var response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
			var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

			if (!response.IsSuccessStatusCode)
			{
				_logger.LogError(
				    "Didar invoice list by deal returned {StatusCode} for deal {DealId}: {Body}",
				    (int)response.StatusCode,
				    dealId,
				    Truncate(json));
				response.EnsureSuccessStatusCode();
			}

			var (invoiceHeaders, totalCount) = ParseInvoiceListPage(json);
			foreach (var invoiceHeader in invoiceHeaders)
			{
				var invoiceId = TryGetString(invoiceHeader, "Id", "id", "InvoiceId", "invoiceId");
				if (string.IsNullOrWhiteSpace(invoiceId))
				{
					continue;
				}

				var detail = await FetchInvoiceByIdAsync(invoiceId, deal, cancellationToken).ConfigureAwait(false);
				invoices.Add(detail ?? ParseOrder(invoiceHeader, deal));
			}

			from += invoiceHeaders.Count;
			if (invoiceHeaders.Count == 0 ||
			    invoiceHeaders.Count < pageSize ||
			    (totalCount.HasValue && from >= totalCount.Value))
			{
				break;
			}
		}

		return invoices;
	}

	private async Task<DidarOrderDto?> FetchInvoiceByIdAsync(
	    string id,
	    JsonElement? parent,
	    CancellationToken cancellationToken)
	{
		var template = ResolveEndpoint(_options.InvoiceGetEndpoint, "api/invoice/get/{id}");
		var path = BuildInvoiceGetPath(id);
		var useGet = template.Contains("{id}", StringComparison.OrdinalIgnoreCase);
		using var request = useGet
		    ? DidarApiRequestBuilder.Create(_options, HttpMethod.Get, path)
		    : DidarApiRequestBuilder.CreateJsonPost(_options, path, new Dictionary<string, object?> { ["id"] = id }, JsonOptions);
		using var response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
		var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

		if (response.StatusCode == HttpStatusCode.NotFound)
		{
			return null;
		}

		if (!response.IsSuccessStatusCode)
		{
			_logger.LogError(
			    "Didar invoice fetch by id returned {StatusCode} for {InvoiceId}: {Body}",
			    (int)response.StatusCode,
			    id,
			    Truncate(json));
			response.EnsureSuccessStatusCode();
		}

		return ParseSingleOrder(json, parent);
	}

	private async Task<string?> ResolveInvoiceBizDomainIdAsync(CancellationToken cancellationToken)
	{
		if (!string.IsNullOrWhiteSpace(_options.InvoiceBizDomainId))
		{
			return _options.InvoiceBizDomainId.Trim();
		}

		if (!string.IsNullOrWhiteSpace(_invoiceBizDomainId))
		{
			return _invoiceBizDomainId;
		}

		return await ResolveInvoiceBizDomainIdFromSellerInfoAsync(cancellationToken).ConfigureAwait(false);
	}

	private async Task<string?> ResolveInvoiceBizDomainIdFromSellerInfoAsync(CancellationToken cancellationToken)
	{
		using var request = DidarApiRequestBuilder.CreateJsonPost(
		    _options,
		    ResolveEndpoint(_options.InvoiceSellerInfoEndpoint, "api/AccountingInvoice/GetSellerInfo"),
		    new Dictionary<string, object?>(),
		    JsonOptions);
		using var response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
		var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

		if (!response.IsSuccessStatusCode)
		{
			_logger.LogError(
			    "Didar invoice seller info returned {StatusCode}: {Body}",
			    (int)response.StatusCode,
			    Truncate(json));
			response.EnsureSuccessStatusCode();
		}

		using var doc = JsonDocument.Parse(json);
		var root = DidarApiEnvelopeParser.ResolveResponse(doc.RootElement);
		_invoiceBizDomainId = TryGetString(root, "BizDomainId", "bizDomainId");
		return _invoiceBizDomainId;
	}

	private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		await ApplyRateLimitAsync(cancellationToken).ConfigureAwait(false);

		var retryCount = Math.Clamp(_options.RetryCount, 0, 5);
		for (var attempt = 1; ; attempt++)
		{
			var response = await _httpClientFactory.CreateClient("DidarApi")
			    .SendAsync(DidarApiRequestBuilder.Clone(request), cancellationToken)
			    .ConfigureAwait(false);

			if (!ShouldRetry(response.StatusCode) || attempt > retryCount)
			{
				return response;
			}

			response.Dispose();
			var delay = TimeSpan.FromMilliseconds(250 * attempt);
			await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
		}
	}

	private async Task ApplyRateLimitAsync(CancellationToken cancellationToken)
	{
		if (_options.RateLimitPerMinute <= 0)
		{
			return;
		}

		var minimumDelay = TimeSpan.FromMinutes(1) / _options.RateLimitPerMinute;
		var elapsed = DateTimeOffset.UtcNow - _lastRequestAt;
		if (elapsed < minimumDelay)
		{
			await Task.Delay(minimumDelay - elapsed, cancellationToken).ConfigureAwait(false);
		}

		_lastRequestAt = DateTimeOffset.UtcNow;
	}

	private static (IReadOnlyList<JsonElement> Items, int? TotalCount) ParseOrderPageItems(string json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return (Array.Empty<JsonElement>(), null);
		}

		using var envelope = DidarApiEnvelopeParser.ParseSearch(json);
		var items = envelope.List;
		return items.ValueKind == JsonValueKind.Array
		    ? (items.EnumerateArray().Select(item => item.Clone()).ToList(), envelope.TotalCount)
		    : (Array.Empty<JsonElement>(), envelope.TotalCount);
	}

	private static (IReadOnlyList<JsonElement> Invoices, int? TotalCount) ParseInvoiceListPage(string json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return (Array.Empty<JsonElement>(), null);
		}

		using var doc = JsonDocument.Parse(json);
		var root = DidarApiEnvelopeParser.ResolveResponse(doc.RootElement);
		var invoices = TryGetElement(root, "Invoices", "invoices", "List", "list");
		if (invoices is null || invoices.Value.ValueKind != JsonValueKind.Array)
		{
			return (Array.Empty<JsonElement>(), TryGetInt32(root, "TotalCount", "totalCount", "Total"));
		}

		return (
		    invoices.Value.EnumerateArray().Select(invoice => invoice.Clone()).ToList(),
		    TryGetInt32(root, "TotalCount", "totalCount", "Total"));
	}

	private static IReadOnlyList<DidarOrderDto> ParseOrderDocuments(JsonElement item)
	{
		return ExtractInvoiceDocuments(item)
		    .Select(d => ParseOrder(d.Invoice, d.Parent))
		    .Where(o => !string.IsNullOrWhiteSpace(o.Id))
		    .ToList();
	}

	private static DidarOrderDto? ParseSingleOrder(string json, JsonElement? parent = null)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return null;
		}

		using var envelope = DidarApiEnvelopeParser.ParseSingle(json);
		var order = ResolveOrderElement(envelope.Value);
		if (order.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
		{
			return null;
		}

		var document = ExtractInvoiceDocuments(order).FirstOrDefault();
		var dto = document.Invoice.ValueKind == JsonValueKind.Undefined
		    ? ParseOrder(order, parent)
		    : ParseOrder(document.Invoice, document.Parent ?? parent);
		return string.IsNullOrWhiteSpace(dto.Id) ? null : dto;
	}

	private static IReadOnlyList<InvoiceDocument> ExtractInvoiceDocuments(JsonElement element)
	{
		var nested = TryGetElement(
		    element,
		    "invoices",
		    "Invoices",
		    "invoice",
		    "Invoice",
		    "invoiceResponse",
		    "InvoiceResponse",
		    "factors",
		    "Factors",
		    "factor",
		    "Factor",
		    "preInvoices",
		    "PreInvoices",
		    "preInvoice",
		    "PreInvoice",
		    "pre-invoices",
		    "Pre-invoices",
		    "proformas",
		    "Proformas",
		    "proforma",
		    "Proforma");

		if (nested is null)
		{
			return [new InvoiceDocument(element, null)];
		}

		return nested.Value.ValueKind switch
		{
			JsonValueKind.Array => nested.Value.EnumerateArray()
			    .Where(item => item.ValueKind == JsonValueKind.Object)
			    .Select(item => new InvoiceDocument(item, element))
			    .ToList(),
			JsonValueKind.Object => [new InvoiceDocument(nested.Value, element)],
			_ => [new InvoiceDocument(element, null)]
		};
	}

	private readonly record struct InvoiceDocument(JsonElement Invoice, JsonElement? Parent);

	private static DidarOrderDto ParseOrder(JsonElement order, JsonElement? parent = null)
	{
		return new DidarOrderDto
		{
			Id = TryGetString(order, "invoiceId", "InvoiceId", "factorId", "FactorId", "preInvoiceId", "PreInvoiceId", "id", "Id") ?? string.Empty,
			DealId = TryGetString(order, "dealId", "DealId", "didarDealId", "DidarDealId", "transactionId", "TransactionId")
		        ?? TryGetString(parent, "dealId", "DealId", "didarDealId", "DidarDealId", "transactionId", "TransactionId", "id", "Id"),
			InvoiceId = TryGetString(order, "invoiceId", "InvoiceId", "factorId", "FactorId", "preInvoiceId", "PreInvoiceId", "id", "Id"),
			OrderNumber = TryGetString(order, "invoiceNumber", "InvoiceNumber", "InvoiceFormattedNumber", "factorNumber", "FactorNumber", "preInvoiceNumber", "PreInvoiceNumber", "number", "Number", "code", "Code"),
			Status = ResolveInvoiceStatus(order),
			CreatedAt = ResolveCreatedAt(order, parent),
			UpdatedAt = TryGetDateTimeOffset(order, "updatedAt", "UpdatedAt", "modifiedAt", "ModifiedAt", "ModifiedDate", "LastModifiedDate")
		        ?? TryGetDateTimeOffset(parent, "updatedAt", "UpdatedAt", "modifiedAt", "ModifiedAt", "ModifiedDate", "LastModifiedDate"),
			Customer = ParseCustomer(order, parent),
			BillingAddress = ParseAddress(order) ?? (parent.HasValue ? ParseAddress(parent.Value) : null),
			Currency = TryGetString(order, "currency", "Currency") ?? TryGetString(parent, "currency", "Currency") ?? "IRR",
			TotalAmount = TryGetDecimal(order, "totalAmount", "TotalAmount", "total", "Total", "price", "Price", "value", "Value", "FinalPrice", "FinalAdjustmentPrice", "TotalFinalPrice") ?? 0,
			DiscountAmount = TryGetDecimal(order, "discountAmount", "DiscountAmount", "discount", "Discount", "TotalDiscount") ?? 0,
			TaxAmount = TryGetDecimal(order, "taxAmount", "TaxAmount", "tax", "Tax", "TotalTaxPrice") ?? 0,
			Items = ParseLines(order),
			RawPayload = order.GetRawText()
		};
	}

	private static DidarOrderCustomerDto ParseCustomer(JsonElement order, JsonElement? parent = null)
	{
		var customer = TryGetElement(order, "customer", "Customer", "person", "Person", "contact", "Contact", "payer", "Payer");
		if (customer is null && parent.HasValue)
		{
			customer = TryGetElement(parent.Value, "customer", "Customer", "person", "Person", "contact", "Contact", "payer", "Payer");
		}

		var buyer = TryGetElement(order, "BuyerInfo", "buyerInfo", "buyer", "Buyer")
		    ?? (parent.HasValue ? TryGetElement(parent.Value, "BuyerInfo", "buyerInfo", "buyer", "Buyer") : null);
		var deal = TryGetElement(order, "Deal", "deal")
		    ?? (parent.HasValue ? TryGetElement(parent.Value, "Deal", "deal") : null);

		if (customer is null)
		{
			return new DidarOrderCustomerDto
			{
				Id = TryGetString(order, "customerId", "CustomerId", "personId", "PersonId", "contactId", "ContactId")
			        ?? TryGetString(parent, "customerId", "CustomerId", "personId", "PersonId", "contactId", "ContactId")
			        ?? TryGetString(deal, "PersonId", "personId", "CompanyId", "companyId"),
				FullName = TryGetString(order, "customerName", "CustomerName", "personName", "PersonName", "contactName", "ContactName")
			        ?? TryGetString(parent, "customerName", "CustomerName", "personName", "PersonName", "contactName", "ContactName")
			        ?? TryGetString(buyer, "BuyerName", "buyerName", "BuyerTitle", "buyerTitle", "name", "Name"),
				Mobile = TryGetString(order, "customerMobile", "CustomerMobile", "mobile", "Mobile")
			        ?? TryGetString(parent, "customerMobile", "CustomerMobile", "mobile", "Mobile")
			        ?? TryGetString(buyer, "BuyerMobilePhone", "buyerMobilePhone", "MobilePhone", "mobilePhone", "mobile", "Mobile"),
				Phone = TryGetString(order, "customerPhone", "CustomerPhone", "phone", "Phone")
			        ?? TryGetString(parent, "customerPhone", "CustomerPhone", "phone", "Phone")
			        ?? TryGetString(buyer, "BuyerPhone", "buyerPhone", "phone", "Phone"),
				Email = TryGetString(order, "customerEmail", "CustomerEmail", "email", "Email")
			        ?? TryGetString(parent, "customerEmail", "CustomerEmail", "email", "Email")
			        ?? TryGetString(buyer, "BuyerEmail", "buyerEmail", "email", "Email")
			};
		}

		var element = customer.Value;
		return new DidarOrderCustomerDto
		{
			Id = TryGetString(element, "id", "Id", "customerId", "CustomerId", "personId", "PersonId")
		        ?? TryGetString(deal, "PersonId", "personId", "CompanyId", "companyId"),
			FullName = TryGetString(element, "fullName", "FullName", "name", "Name", "title", "Title", "displayName", "DisplayName")
		        ?? TryGetString(buyer, "BuyerName", "buyerName", "BuyerTitle", "buyerTitle", "name", "Name"),
			Mobile = TryGetString(element, "mobile", "Mobile", "mobilePhone", "MobilePhone", "cellPhone", "CellPhone")
		        ?? TryGetString(buyer, "BuyerMobilePhone", "buyerMobilePhone", "MobilePhone", "mobilePhone", "mobile", "Mobile"),
			Phone = TryGetString(element, "phone", "Phone", "telephone", "Telephone")
		        ?? TryGetString(buyer, "BuyerPhone", "buyerPhone", "phone", "Phone"),
			Email = TryGetString(element, "email", "Email")
		        ?? TryGetString(buyer, "BuyerEmail", "buyerEmail", "email", "Email")
		};
	}

	private static DidarOrderAddressDto? ParseAddress(JsonElement order)
	{
		var address = TryGetElement(order, "billingAddress", "BillingAddress", "address", "Address", "shippingAddress", "ShippingAddress");

		if (address is null)
		{
			return null;
		}

		var element = address.Value;
		return new DidarOrderAddressDto
		{
			Province = TryGetString(element, "province", "Province", "state", "State"),
			City = TryGetString(element, "city", "City"),
			AddressLine = TryGetString(element, "addressLine", "AddressLine", "address", "Address", "fullAddress", "FullAddress"),
			PostalCode = TryGetString(element, "postalCode", "PostalCode", "zipCode", "ZipCode")
		};
	}

	private static IReadOnlyList<DidarOrderLineDto> ParseLines(JsonElement order)
	{
		var items = TryGetElement(order, "items", "Items", "lines", "Lines", "invoiceItems", "InvoiceItems", "factorItems", "FactorItems", "products", "Products");

		if (items is null || items.Value.ValueKind != JsonValueKind.Array)
		{
			return Array.Empty<DidarOrderLineDto>();
		}

		return items.Value.EnumerateArray().Select(line => new DidarOrderLineDto
		{
			DidarProductId = TryGetString(line, "didarProductId", "DidarProductId", "productId", "ProductId", "id", "Id"),
			Sku = ResolveLineSku(line),
			Title = TryGetString(line, "title", "Title", "name", "Name", "productName", "ProductName"),
			Quantity = TryGetDecimal(line, "quantity", "Quantity", "count", "Count", "qty", "Qty") ?? 0,
			UnitPrice = TryGetDecimal(line, "unitPrice", "UnitPrice", "price", "Price", "fee", "Fee", "unitAmount", "UnitAmount") ?? 0,
			DiscountAmount = TryGetDecimal(line, "discountAmount", "DiscountAmount", "discount", "Discount") ?? 0,
			TaxAmount = TryGetDecimal(line, "taxAmount", "TaxAmount", "tax", "Tax", "TaxPrice", "taxPrice", "TotalTaxPrice", "totalTaxPrice") ?? 0
		}).ToList();
	}

	private static string ResolveLineSku(JsonElement line)
	{
		var direct = TryGetString(line, "sku", "SKU", "code", "Code", "productCode", "ProductCode", "itemCode", "ItemCode");
		if (!string.IsNullOrWhiteSpace(direct))
		{
			return direct;
		}

		var product = TryGetElement(line, "product", "Product", "item", "Item");
		return product is null
		    ? string.Empty
		    : TryGetString(product.Value, "sku", "SKU", "code", "Code", "productCode", "ProductCode", "itemCode", "ItemCode") ?? string.Empty;
	}

	private static string ResolveInvoiceStatus(JsonElement order)
	{
		var status = TryGetString(order, "invoiceStatus", "InvoiceStatus", "status", "Status", "approvalStatus", "ApprovalStatus", "state", "State");
		if (!string.IsNullOrWhiteSpace(status))
		{
			return status;
		}

		var invoiceType = TryGetString(order, "invoiceType", "InvoiceType");
		if (string.Equals(invoiceType, "Invoice", StringComparison.OrdinalIgnoreCase) &&
		    !IsTruthy(order, "IsCanceled", "isCanceled") &&
		    !IsTruthy(order, "IsDeleted", "isDeleted"))
		{
			return "Invoice";
		}

		return invoiceType ?? string.Empty;
	}

	private static DidarOrderSyncInput Map(DidarOrderDto dto)
	{
		return new DidarOrderSyncInput
		{
			DidarOrderId = dto.Id,
			DidarDealId = dto.DealId,
			DidarInvoiceId = dto.InvoiceId ?? dto.Id,
			OrderNumber = dto.OrderNumber,
			Status = dto.Status,
			CreatedAt = dto.CreatedAt,
			UpdatedAt = dto.UpdatedAt,
			Customer = MapCustomer(dto),
			BillingAddress = dto.BillingAddress is null
		        ? null
		        : new DidarOrderAddressInput
		        {
			        Province = dto.BillingAddress.Province,
			        City = dto.BillingAddress.City,
			        AddressLine = dto.BillingAddress.AddressLine,
			        PostalCode = dto.BillingAddress.PostalCode
		        },
			Currency = dto.Currency,
			TotalAmount = dto.TotalAmount,
			DiscountAmount = dto.DiscountAmount,
			TaxAmount = dto.TaxAmount,
			Items = dto.Items.Select(i => new DidarOrderLineInput
			{
				DidarProductId = i.DidarProductId,
				Sku = i.Sku,
				Title = i.Title,
				Quantity = i.Quantity,
				UnitPrice = i.UnitPrice,
				DiscountAmount = i.DiscountAmount,
				TaxAmount = i.TaxAmount
			}).ToList(),
			RawPayload = dto.RawPayload
		};
	}

	private static DidarOrderCustomerInput MapCustomer(DidarOrderDto dto)
	{
		var mobile = NullIfWhiteSpace(dto.Customer.Mobile);
		var phone = NullIfWhiteSpace(dto.Customer.Phone);
		var email = NullIfWhiteSpace(dto.Customer.Email);

		if (email is null && mobile is null && phone is null)
		{
			email = BuildSyntheticCustomerEmail(dto);
		}

		return new DidarOrderCustomerInput
		{
			DidarCustomerId = NullIfWhiteSpace(dto.Customer.Id),
			FullName = NullIfWhiteSpace(dto.Customer.FullName),
			Mobile = mobile,
			Phone = phone,
			Email = email
		};
	}

	private static string BuildSyntheticCustomerEmail(DidarOrderDto dto)
	{
		var key = NullIfWhiteSpace(dto.Customer.Id)
		    ?? NullIfWhiteSpace(dto.DealId)
		    ?? NullIfWhiteSpace(dto.InvoiceId)
		    ?? NullIfWhiteSpace(dto.Id)
		    ?? Guid.NewGuid().ToString("N");

		var normalized = new string(key
		    .Trim()
		    .ToLowerInvariant()
		    .Select(ch => char.IsLetterOrDigit(ch) ? ch : '-')
		    .ToArray()).Trim('-');

		return $"didar-{(string.IsNullOrWhiteSpace(normalized) ? Guid.NewGuid().ToString("N") : normalized)}@corevia.local";
	}

	private static string? NullIfWhiteSpace(string? value)
	{
		return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
	}

	private IReadOnlyCollection<string> ResolveApprovedInvoiceStatuses(IReadOnlyCollection<string>? statuses)
	{
		var values = statuses is { Count: > 0 }
		    ? statuses
		    : _options.ApprovedInvoiceStatuses;

		return values
		    .Where(s => !string.IsNullOrWhiteSpace(s))
		    .Select(s => s.Trim())
		    .Distinct(StringComparer.OrdinalIgnoreCase)
		    .ToList();
	}

	private static bool IsAllowedStatus(string status, IReadOnlyCollection<string> allowedStatuses, bool allowAllStatuses)
	{
		return allowAllStatuses || allowedStatuses.Contains(status, StringComparer.OrdinalIgnoreCase);
	}

	private static bool ShouldFetchDealInvoices(JsonElement item)
	{
		if (item.ValueKind != JsonValueKind.Object)
		{
			return false;
		}

		if (TryGetElement(item, "Invoices", "invoices", "Invoice", "invoice", "InvoiceResponse", "invoiceResponse") is not null)
		{
			return false;
		}

		return TryGetElement(item, "PipelineId", "pipelineId", "PipelineStageId", "pipelineStageId") is not null &&
		    !string.IsNullOrWhiteSpace(TryGetString(item, "Id", "id"));
	}

	private static bool HasProducts(DidarOrderDto order)
	{
		return order.Items.Any(item =>
		    item.Quantity > 0 &&
		    (!string.IsNullOrWhiteSpace(item.DidarProductId) ||
		     !string.IsNullOrWhiteSpace(item.Sku) ||
		     !string.IsNullOrWhiteSpace(item.Title)));
	}

	private static bool IsAfterCursor(DidarOrderDto order, DateTimeOffset? changedAfter)
	{
		if (!changedAfter.HasValue)
		{
			return true;
		}

		return (order.UpdatedAt ?? order.CreatedAt) > changedAfter.Value;
	}

	private string ResolveCursorName()
	{
		return string.IsNullOrWhiteSpace(_options.OrderCursorName)
		    ? "DidarApprovedInvoices.ChangedAfter"
		    : _options.OrderCursorName.Trim();
	}

	private static bool ShouldRetry(HttpStatusCode statusCode)
	{
		var numeric = (int)statusCode;
		return statusCode == HttpStatusCode.TooManyRequests || numeric >= 500;
	}

	private static JsonElement ResolveOrderArray(JsonElement root)
	{
		if (root.ValueKind == JsonValueKind.Array)
		{
			return root;
		}

		if (root.TryGetProperty("data", out var data))
		{
			return ResolveOrderArray(data);
		}

		if (root.TryGetProperty("Response", out var response))
		{
			return ResolveOrderArray(response);
		}

		if (root.TryGetProperty("List", out var list))
		{
			return list;
		}

		if (root.TryGetProperty("items", out var items))
		{
			return items;
		}

		if (root.TryGetProperty("orders", out var orders))
		{
			return orders;
		}

		if (root.TryGetProperty("invoices", out var invoices))
		{
			return invoices;
		}

		return default;
	}

	private static JsonElement ResolveOrderElement(JsonElement root)
	{
		if (root.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
		{
			return default;
		}

		if (root.ValueKind == JsonValueKind.Array)
		{
			return root.EnumerateArray().FirstOrDefault();
		}

		if (root.ValueKind != JsonValueKind.Object)
		{
			return default;
		}

		if (root.TryGetProperty("data", out var data))
		{
			return ResolveOrderElement(data);
		}

		if (root.TryGetProperty("item", out var item))
		{
			return item;
		}

		if (root.TryGetProperty("order", out var order))
		{
			return order;
		}

		if (root.TryGetProperty("Invoice", out var invoice))
		{
			return invoice;
		}

		if (root.TryGetProperty("invoice", out invoice))
		{
			return invoice;
		}

		if (root.TryGetProperty("InvoiceResponse", out invoice))
		{
			return invoice;
		}

		if (root.TryGetProperty("invoiceResponse", out invoice))
		{
			return invoice;
		}

		if (root.TryGetProperty("Factor", out var factor))
		{
			return factor;
		}

		if (root.TryGetProperty("factor", out factor))
		{
			return factor;
		}

		return root;
	}

	private static JsonElement? TryGetElement(JsonElement element, params string[] propertyNames)
	{
		if (element.ValueKind != JsonValueKind.Object)
		{
			return null;
		}

		foreach (var propertyName in propertyNames)
		{
			if (element.TryGetProperty(propertyName, out var property))
			{
				return property;
			}
		}

		foreach (var property in element.EnumerateObject())
		{
			if (propertyNames.Contains(property.Name, StringComparer.OrdinalIgnoreCase))
			{
				return property.Value;
			}
		}

		return null;
	}

	private static JsonElement? TryGetElement(JsonElement? element, params string[] propertyNames)
	{
		return element.HasValue ? TryGetElement(element.Value, propertyNames) : null;
	}

	private static string? TryGetString(JsonElement element, params string[] propertyNames)
	{
		var property = TryGetElement(element, propertyNames);
		if (property is null)
		{
			return null;
		}

		return property.Value.ValueKind switch
		{
			JsonValueKind.String => property.Value.GetString(),
			JsonValueKind.Number => property.Value.GetRawText(),
			JsonValueKind.True => "true",
			JsonValueKind.False => "false",
			_ => null
		};
	}

	private static string? TryGetString(JsonElement? element, params string[] propertyNames)
	{
		return element.HasValue ? TryGetString(element.Value, propertyNames) : null;
	}

	private static int? TryGetInt32(JsonElement element, params string[] propertyNames)
	{
		var property = TryGetElement(element, propertyNames);
		if (property is null)
		{
			return null;
		}

		if (property.Value.ValueKind == JsonValueKind.Number && property.Value.TryGetInt32(out var number))
		{
			return number;
		}

		return property.Value.ValueKind == JsonValueKind.String &&
		    int.TryParse(property.Value.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)
		        ? parsed
		        : null;
	}

	private static bool IsTruthy(JsonElement element, params string[] propertyNames)
	{
		var property = TryGetElement(element, propertyNames);
		return property?.ValueKind switch
		{
			JsonValueKind.True => true,
			JsonValueKind.String => bool.TryParse(property.Value.GetString(), out var parsed) && parsed,
			JsonValueKind.Number => property.Value.TryGetInt32(out var parsed) && parsed != 0,
			_ => false
		};
	}

	private static decimal? TryGetDecimal(JsonElement element, params string[] propertyNames)
	{
		var property = TryGetElement(element, propertyNames);
		if (property is null)
		{
			return null;
		}

		if (property.Value.ValueKind == JsonValueKind.Number && property.Value.TryGetDecimal(out var number))
		{
			return number;
		}

		return property.Value.ValueKind == JsonValueKind.String &&
		    decimal.TryParse(property.Value.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)
		        ? parsed
		        : null;
	}

	private static decimal? TryGetDecimal(JsonElement? element, params string[] propertyNames)
	{
		return element.HasValue ? TryGetDecimal(element.Value, propertyNames) : null;
	}

	private static DateTimeOffset? TryGetDateTimeOffset(JsonElement element, params string[] propertyNames)
	{
		var value = TryGetString(element, propertyNames);
		return DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
		    ? parsed
		    : null;
	}

	private static DateTimeOffset? TryGetDateTimeOffset(JsonElement? element, params string[] propertyNames)
	{
		return element.HasValue ? TryGetDateTimeOffset(element.Value, propertyNames) : null;
	}

	private static DateTimeOffset ResolveCreatedAt(JsonElement order, JsonElement? parent = null)
	{
		return TryGetDateTimeOffset(order, "createdAt", "CreatedAt")
		    ?? TryGetDateTimeOffset(order, "CreateDate")
		    ?? TryGetDateTimeOffset(order, "RegisterTime")
		    ?? TryGetDateTimeOffset(order, "Date")
		    ?? TryGetDateTimeOffset(order, "updatedAt", "UpdatedAt")
		    ?? TryGetDateTimeOffset(order, "modifiedAt", "ModifiedAt", "ModifiedDate")
		    ?? TryGetDateTimeOffset(parent, "createdAt", "CreatedAt")
		    ?? TryGetDateTimeOffset(parent, "CreateDate")
		    ?? TryGetDateTimeOffset(parent, "RegisterTime")
		    ?? TryGetDateTimeOffset(parent, "Date")
		    ?? TryGetDateTimeOffset(parent, "updatedAt", "UpdatedAt")
		    ?? TryGetDateTimeOffset(parent, "modifiedAt", "ModifiedAt", "ModifiedDate")
		    ?? DateTimeOffset.MinValue;
	}

	private static string ResolveEndpoint(string configured, string fallback)
	{
		return string.IsNullOrWhiteSpace(configured) ? fallback : configured.TrimStart('/');
	}

	private static string Truncate(string value) => value.Length <= 500 ? value : value[..500];

	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNameCaseInsensitive = true,
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase
	};
}
