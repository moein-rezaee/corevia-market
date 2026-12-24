using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BusinessIdExtension.Core;
using DidarSyncService.Application.Contracts;
using DidarSyncService.Application.Options;
using DidarSyncService.Domain.Ports;
using HttpClientRestExtension.Abstractions;
using HttpClientRestExtension.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension.Core.EntityNames;

namespace DidarSyncService.Infrastructure.Sepidar;

internal sealed class CatalogOrderDispatcher(
    IHttpRestClientFactory restClientFactory,
    IOptions<DidarSyncOptions> options,
    ILogger<CatalogOrderDispatcher> logger) : ISepidarOrderDispatcher
{
    private readonly IHttpRestClient _orderClient = restClientFactory.Get("OrderService");
    private readonly DidarOrderDispatchOptions _options = options.Value.OrderDispatch;

    public Task<SepidarOrderDispatchResult> CreateOrderAsync(
        DidarOrderSyncInput input,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            throw new InvalidOperationException("Didar order dispatch is disabled by DidarSync:OrderDispatch:Enabled.");
        }

        if (string.IsNullOrWhiteSpace(_options.DefaultCurrencyId) ||
            string.IsNullOrWhiteSpace(_options.DefaultSaleTypeId) ||
            string.IsNullOrWhiteSpace(_options.DefaultStockId))
        {
            throw new InvalidOperationException(
                "Didar order dispatch requires DidarSync:OrderDispatch default currency, sale type, and stock ids.");
        }

        return CreateOrderCoreAsync(input, cancellationToken);
    }

    private async Task<SepidarOrderDispatchResult> CreateOrderCoreAsync(
        DidarOrderSyncInput input,
        CancellationToken cancellationToken)
    {
        var payload = BuildPayload(input);
        var configuredEndpoint = _options.OrderServiceEndpoint?.Trim();
        var endpoint = "v1/api/Order";
        if (!string.IsNullOrWhiteSpace(configuredEndpoint))
        {
            if (Uri.TryCreate(configuredEndpoint, UriKind.Absolute, out var absoluteEndpoint))
            {
                endpoint = absoluteEndpoint.AbsolutePath.Trim('/');
                if (string.IsNullOrWhiteSpace(endpoint))
                {
                    endpoint = "v1/api/Order";
                }

                logger.LogWarning(
                    "DidarSync OrderServiceEndpoint must be a relative path; normalized configured value '{ConfiguredEndpoint}' to '{Endpoint}'.",
                    configuredEndpoint,
                    endpoint);
            }
            else
            {
                endpoint = configuredEndpoint.TrimStart('/');
            }
        }

        try
        {
            var response = await _orderClient.PostAsync(endpoint, payload, ct: cancellationToken).ConfigureAwait(false);
            var orderId = ResolveCreatedOrderId(response);
            if (string.IsNullOrWhiteSpace(orderId))
            {
                throw new InvalidOperationException("OrderService response did not include order id.");
            }

            return new SepidarOrderDispatchResult(
                orderId,
                SepidarInvoiceId: null,
                SepidarCustomerId: string.Empty,
                CustomerCreated: false,
                RequestPayload: JsonSerializer.Serialize(payload, JsonOptions),
                ResponsePayload: response);
        }
        catch (HttpRequestFailedException ex)
        {
            var requestPayload = JsonSerializer.Serialize(payload, JsonOptions);
            logger.LogError(
                ex,
                "Failed to dispatch Didar order {DidarOrderId} to OrderService. StatusCode: {StatusCode}. Response: {Response}. Request: {Request}",
                input.DidarOrderId,
                (int)ex.StatusCodeValue,
                Slice(ex.ResponseBody),
                Slice(requestPayload));
            throw new SepidarOrderDispatchFailedException(
                $"OrderService returned {(int)ex.StatusCodeValue} while creating order: {ExtractProblemMessage(ex.ResponseBody) ?? ex.Message}",
                (int)ex.StatusCodeValue,
                requestPayload,
                ex.ResponseBody,
                ex);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to dispatch Didar order {DidarOrderId} to OrderService.", input.DidarOrderId);
            throw;
        }
    }

    private object BuildPayload(DidarOrderSyncInput input)
    {
        return new
        {
            basketId = BuildStableBasketId(input.DidarInvoiceId ?? input.DidarOrderId),
            customerId = (string?)null,
            customerPhone = FirstNonEmpty(input.Customer.Mobile, input.Customer.Phone),
            customerEmail = input.Customer.Email,
            customerFirstName = ResolveFirstName(input.Customer.FullName),
            customerLastName = ResolveLastName(input.Customer.FullName),
            billingAddress = input.BillingAddress?.AddressLine,
            billingCity = input.BillingAddress?.City,
            billingState = input.BillingAddress?.Province,
            billingPostcode = input.BillingAddress?.PostalCode,
            stockId = ResolveConfiguredBusinessId(_options.DefaultStockId, SepidarEntityNames.Stock),
            currencyId = ResolveConfiguredBusinessId(_options.DefaultCurrencyId, SepidarEntityNames.Currency),
            saleTypeId = ResolveConfiguredBusinessId(_options.DefaultSaleTypeId, SepidarEntityNames.SaleType),
            addressId = (string?)null,
            deliveryMethod = (string?)null,
            paymentMethod = (string?)null,
            totalAmount = input.TotalAmount,
            items = input.Items.Select(line =>
            {
                if (string.IsNullOrWhiteSpace(line.Sku))
                {
                    throw new SepidarOrderDispatchMappingException(
                        "Didar order line is missing SKU.",
                        "MissingSku");
                }

                var quantity = decimal.ToDouble(line.Quantity);
                var unitPrice = decimal.ToDouble(line.UnitPrice);
                var discount = decimal.ToDouble(line.DiscountAmount);
                var tax = decimal.ToDouble(line.TaxAmount);
                var netPrice = decimal.ToDouble((line.Quantity * line.UnitPrice) - line.DiscountAmount + line.TaxAmount);

                return new
                {
                    itemId = line.Sku,
                    tracingId = (string?)null,
                    stockId = ResolveConfiguredBusinessId(_options.DefaultStockId, SepidarEntityNames.Stock),
                    saleTypeId = ResolveConfiguredBusinessId(_options.DefaultSaleTypeId, SepidarEntityNames.SaleType),
                    unitId = (string?)null,
                    quantity,
                    secondaryQuantity = (double?)null,
                    fee = unitPrice,
                    price = unitPrice,
                    discount,
                    tax = (double?)tax,
                    duty = (double?)null,
                    addition = (double?)null,
                    netPrice
                };
            }).ToArray()
        };
    }

    private static Guid BuildStableBasketId(string didarOrderId)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"didar:{didarOrderId.Trim()}"));
        return new Guid(bytes[..16]);
    }

    private static string? ResolveConfiguredBusinessId(string? configuredId, string entityName)
    {
        if (string.IsNullOrWhiteSpace(configuredId))
        {
            return configuredId;
        }

        var trimmed = configuredId.Trim();
        return int.TryParse(trimmed, out var providerId)
            ? BusinessIdGenerator.ToBusinessId("sepidar", entityName, providerId)
            : trimmed;
    }

    private static string? ResolveCreatedOrderId(string response)
    {
        if (string.IsNullOrWhiteSpace(response))
        {
            return null;
        }

        using var doc = JsonDocument.Parse(response);
        return TryGetString(doc.RootElement, "id")
            ?? TryGetString(doc.RootElement, "Id")
            ?? TryGetString(doc.RootElement, "orderId")
            ?? TryGetString(doc.RootElement, "OrderId");
    }

    private static string? TryGetString(JsonElement element, string propertyName)
    {
        return element.ValueKind == JsonValueKind.Object &&
            element.TryGetProperty(propertyName, out var property) &&
            property.ValueKind == JsonValueKind.String
                ? property.GetString()
                : null;
    }

    private static string? FirstNonEmpty(params string?[] values)
    {
        return values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();
    }

    private static string Slice(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return value.Length <= 2048 ? value : value[..2048];
    }

    private static string? ExtractProblemMessage(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            var errorCode = TryGetString(root, "errorCode");
            var detail = TryGetString(root, "detail") ?? TryGetString(root, "Detail");
            var title = TryGetString(root, "title") ?? TryGetString(root, "Title");
            var message = TryGetString(root, "message") ?? TryGetString(root, "Message");
            var text = FirstNonEmpty(detail, title, message);
            return string.IsNullOrWhiteSpace(errorCode)
                ? text
                : string.IsNullOrWhiteSpace(text)
                    ? errorCode
                    : $"{errorCode}: {text}";
        }
        catch
        {
            return body;
        }
    }

    private static string ResolveFirstName(string? fullName)
    {
        var value = FirstNonEmpty(fullName);
        if (value is null)
        {
            return "Guest";
        }

        var index = value.IndexOf(' ', StringComparison.Ordinal);
        return index <= 0 ? value : value[..index];
    }

    private static string? ResolveLastName(string? fullName)
    {
        var value = FirstNonEmpty(fullName);
        if (value is null)
        {
            return null;
        }

        var index = value.IndexOf(' ', StringComparison.Ordinal);
        return index <= 0 || index == value.Length - 1 ? null : value[(index + 1)..];
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
}
