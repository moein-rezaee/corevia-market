using System.Net.Http.Json;
using ErrorHandling.Core.Exceptions;
using InvoiceService.Domain.Clients;
using InvoiceService.Domain.Ports;
using Microsoft.Extensions.Logging;

namespace InvoiceService.Infrastructure.ServiceClients;

internal sealed class SepidarGatewayClient : ISepidarGatewayClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<SepidarGatewayClient> _logger;

    public SepidarGatewayClient(
        HttpClient httpClient,
        ILogger<SepidarGatewayClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<SepidarInvoiceResponseDto> CreateInvoiceAsync(
        SepidarInvoiceRequestDto request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("/v1/api/Invoices/", request, cancellationToken)
                .ConfigureAwait(false);

            response.EnsureSuccessStatusCode();

            var invoiceResponse = await response.Content.ReadFromJsonAsync<SepidarInvoiceResponseDto>(cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            if (invoiceResponse is null)
            {
                throw new ExternalServiceException("Failed to deserialize Sepidar invoice response");
            }

            _logger.LogInformation("Created invoice in Sepidar: InvoiceID={InvoiceID}, Number={Number}", 
                invoiceResponse.InvoiceID, invoiceResponse.Number);

            return invoiceResponse;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Sepidar rejected invoice creation. Status={Status}", ex.StatusCode);
            throw new ExternalServiceException("Failed to create invoice in Sepidar", innerException: ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create invoice in Sepidar");
            throw;
        }
    }
}
