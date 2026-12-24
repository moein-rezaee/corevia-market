using System.Linq;
using HttpClientRestExtension.Abstractions;
using HttpClientRestExtension.Core.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HttpClientRestExtension.Core;

internal sealed class HttpRestClientFactory : IHttpRestClientFactory
{
    private readonly IDictionary<string, IHttpRestClientProvider> _providers;
    private readonly RestClientOptions _options;
    private readonly ILogger<HttpRestClientFactory> _logger;

    public HttpRestClientFactory(
        IEnumerable<IHttpRestClientProvider> providers,
        IOptions<RestClientOptions> options,
        ILogger<HttpRestClientFactory> logger)
    {
        _providers = providers.ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);
        _options = options.Value;
        _logger = logger;
    }

    public IHttpRestClient GetDefault()
    {
        _logger.LogDebug("Resolving default HTTP rest client provider {Provider}", _options.DefaultProvider);
        return Get(_options.DefaultProvider);
    }

    public IHttpRestClient Get(string provider)
    {
        if (string.IsNullOrWhiteSpace(provider))
        {
            throw new ArgumentException("Provider name is required", nameof(provider));
        }

        if (!_providers.TryGetValue(provider, out var clientProvider))
        {
            throw new InvalidOperationException($"HTTP rest client provider '{provider}' is not registered. Available: {string.Join(", ", _providers.Keys)}");
        }

        return clientProvider.CreateClient();
    }

    public IReadOnlyCollection<string> GetAllProviders() => _providers.Keys.ToArray();
}
