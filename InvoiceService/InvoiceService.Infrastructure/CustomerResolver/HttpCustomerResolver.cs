using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BusinessIdExtension.Core;
using Microsoft.Extensions.Logging;
using InvoiceService.Domain.Ports;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace InvoiceService.Infrastructure.CustomerResolver;

/// <summary>
/// Resolves CustomerId by calling CustomerService's ByPhone endpoint.
/// </summary>
internal sealed class HttpCustomerResolver : ICustomerResolver
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<HttpCustomerResolver> _logger;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public HttpCustomerResolver(HttpClient httpClient, ILogger<HttpCustomerResolver> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<string?> GetCustomerIdByPhoneAsync(string phoneNumber, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            return null;
        }

        try
        {
            _logger.LogDebug("Resolving CustomerId for phone {Phone}", MaskPhone(phoneNumber));
            
            var lookup = await GetCustomerByPhoneAsync(phoneNumber, fresh: false, cancellationToken)
                .ConfigureAwait(false);

            var customer = lookup.Customer;
            if (lookup.NotFound)
            {
                _logger.LogInformation(
                    "Customer not found in cache-backed lookup for phone {Phone}; retrying fresh lookup",
                    MaskPhone(phoneNumber));

                customer = (await GetCustomerByPhoneAsync(phoneNumber, fresh: true, cancellationToken)
                        .ConfigureAwait(false))
                    .Customer;
            }

            if (customer is null || string.IsNullOrWhiteSpace(customer.Id))
            {
                _logger.LogDebug("No customer found for phone {Phone}", MaskPhone(phoneNumber));
                return null;
            }

            if (!IsSepidarCustomerBusinessId(customer.Id))
            {
                _logger.LogWarning(
                    "CustomerService returned invalid Sepidar customer BusinessId {CustomerId} for phone {Phone}",
                    customer.Id,
                    MaskPhone(phoneNumber));
                return null;
            }

            _logger.LogDebug("Resolved CustomerId {CustomerId} for phone {Phone}", customer.Id, MaskPhone(phoneNumber));
            return customer.Id;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Failed to connect to CustomerService");
            return null;
        }
        catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
        {
            _logger.LogError(ex, "CustomerService request timed out");
            return null;
        }
    }

    private async Task<CustomerLookupResult> GetCustomerByPhoneAsync(
        string phoneNumber,
        bool fresh,
        CancellationToken cancellationToken)
    {
        var path = $"v1/api/Customer/ByPhone/{Uri.EscapeDataString(phoneNumber)}";
        if (fresh)
        {
            path += "?fresh=true";
        }

        using var response = await _httpClient.GetAsync(path, cancellationToken).ConfigureAwait(false);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return new CustomerLookupResult(null, NotFound: true);
        }

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "CustomerService returned {StatusCode} for {Mode} phone lookup",
                response.StatusCode,
                fresh ? "fresh" : "cache-backed");
            return new CustomerLookupResult(null, NotFound: false);
        }

        var customer = await response.Content
            .ReadFromJsonAsync<CustomerResponse>(JsonOptions, cancellationToken)
            .ConfigureAwait(false);

        return new CustomerLookupResult(customer, NotFound: false);
    }

    private static bool IsSepidarCustomerBusinessId(string customerId)
    {
        return BusinessIdGenerator
            .TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Customer, customerId)
            .HasValue;
    }

    private static string MaskPhone(string phone)
    {
        if (phone.Length <= 4) return "****";
        return phone[..3] + "****" + phone[^2..];
    }

    private sealed class CustomerResponse
    {
        public string? Id { get; set; }
    }

    private readonly record struct CustomerLookupResult(CustomerResponse? Customer, bool NotFound);
}
