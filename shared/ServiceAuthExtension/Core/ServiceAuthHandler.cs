using System.Net.Http.Headers;
using Microsoft.Extensions.Logging;
using ServiceAuthExtension.Abstractions;

namespace ServiceAuthExtension.Core;

/// <summary>
/// DelegatingHandler that adds M2M Bearer token to outgoing requests.
/// </summary>
public class ServiceAuthHandler : DelegatingHandler
{
    private readonly IServiceTokenProvider _tokenProvider;
    private readonly ILogger<ServiceAuthHandler> _logger;

    public ServiceAuthHandler(IServiceTokenProvider tokenProvider, ILogger<ServiceAuthHandler> logger)
    {
        _tokenProvider = tokenProvider;
        _logger = logger;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Headers.Authorization is null)
        {
            var token = await _tokenProvider.GetTokenAsync(cancellationToken);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            _logger.LogDebug("Adding Bearer token to request: {Method} {Uri}", request.Method, request.RequestUri);
        }
        else
        {
            _logger.LogDebug("Preserving existing Authorization header for request: {Method} {Uri}", request.Method, request.RequestUri);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
