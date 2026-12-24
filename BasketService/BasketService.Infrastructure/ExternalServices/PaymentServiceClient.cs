using System.Text.Json;
using BasketService.Domain.Ports;
using HttpClientRestExtension.Abstractions;
using HttpClientRestExtension.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BasketService.Infrastructure.ExternalServices;

internal sealed class PaymentServiceClient : IPaymentService
{
    private readonly IHttpRestClient _client;
    private readonly ILogger<PaymentServiceClient> _logger;
    private readonly PaymentServiceOptions _options;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public PaymentServiceClient(
        IHttpRestClient client,
        IOptions<PaymentServiceOptions> options,
        ILogger<PaymentServiceClient> logger,
        IHttpContextAccessor httpContextAccessor)
    {
        _client = client;
        _options = options.Value;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<StartPaymentResult> StartPaymentAsync(
        StartPaymentRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var headers = CreateForwardHeaders();
            if (headers is null)
            {
                return new StartPaymentResult(
                    string.Empty,
                    string.Empty,
                    false,
                    "Authorization header is required to start payment for the current user.");
            }

            var payload = new
            {
                OrderId = request.OrderId,
                InvoiceId = request.InvoiceId,
                Amount = request.Amount,
                Provider = request.Provider,
                ReturnUrl = request.ReturnUrl,
                CallbackUrl = request.CallbackUrl
            };

            var url = $"{_options.BaseUrl}/v1/api/Payment";
            var response = await _client.PostAsync(url, payload, headers: headers, ct: cancellationToken).ConfigureAwait(false);

            var result = JsonSerializer.Deserialize<StartPaymentResponse>(response, JsonOptions);
            if (result is null || string.IsNullOrWhiteSpace(result.RedirectUrl))
            {
                return new StartPaymentResult(string.Empty, string.Empty, false, "Failed to deserialize payment response or missing redirect URL");
            }

            return new StartPaymentResult(result.PaymentId, result.RedirectUrl, true, null);
        }
        catch (HttpRequestFailedException ex)
        {
            _logger.LogError(ex, "Failed to start payment in PaymentService. Response: {Response}", ex.ResponseBody);
            return new StartPaymentResult(string.Empty, string.Empty, false, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start payment in PaymentService");
            return new StartPaymentResult(string.Empty, string.Empty, false, ex.Message);
        }
    }

    private IDictionary<string, string>? CreateForwardHeaders()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        var authHeader = httpContext?.Request?.Headers.Authorization.ToString();

        if (!string.IsNullOrWhiteSpace(authHeader))
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Authorization"] = authHeader
            };
        }

        _logger.LogWarning("No Authorization header found; cannot start payment without user token");
        return null;
    }

    private sealed record StartPaymentResponse(string PaymentId, string RedirectUrl);
}

public sealed class PaymentServiceOptions
{
    public const string SectionName = "PaymentService";
    public string BaseUrl { get; set; } = "http://payment-service:5273";
}
