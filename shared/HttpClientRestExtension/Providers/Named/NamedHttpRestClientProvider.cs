using HttpClientRestExtension.Abstractions;
using Microsoft.Extensions.Logging;

namespace HttpClientRestExtension.Providers.Named;

public sealed class NamedHttpRestClientProvider(
    string providerName,
    string httpClientName,
    IHttpClientFactory httpClientFactory,
    IDictionary<string, string>? defaultHeaders,
    ILoggerFactory loggerFactory) : IHttpRestClientProvider
{
    private readonly string _providerName = providerName;
    private readonly string _httpClientName = httpClientName;
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly IDictionary<string, string>? _defaultHeaders = defaultHeaders;
    private readonly ILoggerFactory _loggerFactory = loggerFactory;

    public string Name => _providerName;

    public IHttpRestClient CreateClient()
    {
        var httpClient = _httpClientFactory.CreateClient(_httpClientName);
        var logger = _loggerFactory.CreateLogger<NamedHttpRestClient>();
        return new NamedHttpRestClient(httpClient, _defaultHeaders, logger);
    }
}
