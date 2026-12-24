using System.Net.Http.Json;
using ErrorHandling.Core.Exceptions;
using InvoiceService.Domain.Clients;
using InvoiceService.Domain.Ports;
using Microsoft.Extensions.Logging;

namespace InvoiceService.Infrastructure.ServiceClients;

internal sealed class OrderServiceClient : IOrderServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OrderServiceClient> _logger;

    public OrderServiceClient(
        HttpClient httpClient,
        ILogger<OrderServiceClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<OrderDto?> GetOrderByIdAsync(string orderId, CancellationToken cancellationToken = default)
    {
        try
        {
            var order = await _httpClient.GetFromJsonAsync<OrderDto>($"/v1/api/Order/{orderId}", cancellationToken)
                .ConfigureAwait(false);

            return order;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            _logger.LogWarning("Order {OrderId} not found (404)", orderId);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch Order {OrderId} from OrderService", orderId);
            throw new ExternalServiceException($"Failed to fetch order '{orderId}' from OrderService", innerException: ex);
        }
    }
}
