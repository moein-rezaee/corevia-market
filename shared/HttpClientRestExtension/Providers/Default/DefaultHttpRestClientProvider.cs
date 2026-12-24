using HttpClientRestExtension.Abstractions;
using HttpClientRestExtension.Core;
using HttpClientRestExtension.Core.Contracts;
using HttpClientRestExtension.Core.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HttpClientRestExtension.Providers.Default;

internal sealed class DefaultHttpRestClientProvider(
    IHttpClientFactory httpClientFactory,
    IRequestUriBuilder uriBuilder,
    IHeadersApplier headersApplier,
    IHttpContentFactory contentFactory,
    IHttpResponseReader responseReader,
    ILoggerFactory loggerFactory,
    IOptionsMonitor<RestClientOptions> optionsMonitor) : IHttpRestClientProvider
{
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly IRequestUriBuilder _uriBuilder = uriBuilder;
    private readonly IHeadersApplier _headersApplier = headersApplier;
    private readonly IHttpContentFactory _contentFactory = contentFactory;
    private readonly IHttpResponseReader _responseReader = responseReader;
    private readonly ILoggerFactory _loggerFactory = loggerFactory;
    private readonly IOptionsMonitor<RestClientOptions> _optionsMonitor = optionsMonitor;

    public string Name => RestClientProviderNames.Default;

    public IHttpRestClient CreateClient()
    {
        var logger = _loggerFactory.CreateLogger<DefaultHttpRestClient>();
        return new DefaultHttpRestClient(Name, _httpClientFactory, _uriBuilder, _headersApplier, _contentFactory, _responseReader, _optionsMonitor, _loggerFactory, logger);
    }
}
