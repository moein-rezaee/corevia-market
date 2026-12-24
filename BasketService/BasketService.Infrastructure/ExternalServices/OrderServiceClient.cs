using System.Text.Json;
using BasketService.Domain.Ports;
using HttpClientRestExtension.Abstractions;
using HttpClientRestExtension.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BasketService.Infrastructure.ExternalServices;

internal sealed class OrderServiceClient : IOrderService
{
    private readonly IHttpRestClient _client;
    private readonly ILogger<OrderServiceClient> _logger;
    private readonly OrderServiceOptions _options;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public OrderServiceClient(
        IHttpRestClient client,
        IOptions<OrderServiceOptions> options,
        ILogger<OrderServiceClient> logger)
    {
        _client = client;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<CreateOrderResult> CreateOrderAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var payload = new
            {
                BasketId = request.BasketId,
                CustomerId = request.CustomerId,
                CurrencyId = request.CurrencyId,
                SaleTypeId = request.SaleTypeId,
                AddressId = request.AddressId,
                DeliveryMethod = request.DeliveryMethod,
                PaymentMethod = request.PaymentMethod,
                TotalAmount = request.TotalAmount,
                Items = request.Items.Select(i => new
                {
                    ItemId = i.ItemId,
                    TracingId = i.TracingId,
                    StockId = i.StockId,
                    Quantity = i.Quantity,
                    SecondaryQuantity = i.SecondaryQuantity,
                    Fee = i.Fee,
                    Price = i.Price,
                    Discount = i.Discount,
                    Tax = i.Tax,
                    Duty = i.Duty,
                    Addition = i.Addition,
                    NetPrice = i.NetPrice
                }).ToArray()
            };

            var url = $"{_options.BaseUrl}/v1/api/Order";
            var response = await _client.PostAsync(url, payload, ct: cancellationToken).ConfigureAwait(false);

            var result = JsonSerializer.Deserialize<CreateOrderResponse>(response, JsonOptions);
            if (result is null)
            {
                return new CreateOrderResult(string.Empty, null, false, "Failed to deserialize order response");
            }

            return new CreateOrderResult(result.Id, result.Number, true, null);
        }
        catch (HttpRequestFailedException ex)
        {
            _logger.LogError(ex, "Failed to create order in OrderService. Response: {Response}", ex.ResponseBody);
            var parsed = TryParseProblem(ex.ResponseBody);
            var message = parsed.Message ?? ex.Message;
            return new CreateOrderResult(
                string.Empty,
                null,
                false,
                message,
                parsed.ErrorCode,
                (int)ex.StatusCodeValue);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create order in OrderService");
            return new CreateOrderResult(string.Empty, null, false, ex.Message);
        }
    }

    private sealed record CreateOrderResponse(string Id, string? Number);
    private sealed record ProblemPayload(string? Title, string? Detail, string? ErrorCode, string? Message);

    private static (string? Message, string? ErrorCode) TryParseProblem(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return (null, null);
        }

        try
        {
            var payload = JsonSerializer.Deserialize<ProblemPayload>(body, JsonOptions);
            if (payload is null)
            {
                return (body, null);
            }

            var message = !string.IsNullOrWhiteSpace(payload.Detail)
                ? payload.Detail
                : !string.IsNullOrWhiteSpace(payload.Title)
                    ? payload.Title
                    : !string.IsNullOrWhiteSpace(payload.Message)
                        ? payload.Message
                        : body;

            return (message, payload.ErrorCode);
        }
        catch
        {
            return (body, null);
        }
    }
}

public sealed class OrderServiceOptions
{
    public const string SectionName = "OrderService";
    public string BaseUrl { get; set; } = "http://order-service:5271";
}
