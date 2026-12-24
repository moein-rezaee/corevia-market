using HttpClientRestExtension.Abstractions;
using HttpClientRestExtension.Core.Contracts;
using HttpClientRestExtension.Core.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HttpClientRestExtension.Core;

internal sealed class DefaultHttpRestClient : IHttpRestClient
{
    private readonly string _clientName;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<DefaultHttpRestClient> _logger;
    private readonly ILoggerFactory _loggerFactory;
    private readonly IOptionsMonitor<RestClientOptions> _optionsMonitor;
    private readonly IRequestUriBuilder _uriBuilder;
    private readonly IHeadersApplier _headersApplier;
    private readonly IHttpContentFactory _contentFactory;
    private readonly IHttpResponseReader _responseReader;

    public DefaultHttpRestClient(
        string clientName,
        IHttpClientFactory httpClientFactory,
        IRequestUriBuilder uriBuilder,
        IHeadersApplier headersApplier,
        IHttpContentFactory contentFactory,
        IHttpResponseReader responseReader,
        IOptionsMonitor<RestClientOptions> optionsMonitor,
        ILoggerFactory loggerFactory,
        ILogger<DefaultHttpRestClient> logger)
    {
        _clientName = clientName;
        _httpClientFactory = httpClientFactory;
        _uriBuilder = uriBuilder;
        _headersApplier = headersApplier;
        _contentFactory = contentFactory;
        _responseReader = responseReader;
        _optionsMonitor = optionsMonitor;
        _loggerFactory = loggerFactory;
        _logger = logger;
    }

    public Task<string> GetAsync(string path, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default)
        => CreateExecutor().GetAsync(path, headers, query, ct);

    public Task<string> PostAsync(string path, object? body = null, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default)
        => CreateExecutor().PostAsync(path, body, headers, query, ct);

    public Task<string> PutAsync(string path, object? body = null, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default)
        => CreateExecutor().PutAsync(path, body, headers, query, ct);

    public Task<string> PatchAsync(string path, object? body = null, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default)
        => CreateExecutor().PatchAsync(path, body, headers, query, ct);

    public Task<string> DeleteAsync(string path, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default)
        => CreateExecutor().DeleteAsync(path, headers, query, ct);

    private IHttpRequestExecutor CreateExecutor()
    {
        var httpClient = _httpClientFactory.CreateClient(_clientName);
        _logger.LogDebug("Creating HTTP executor for client {ClientName}", _clientName);
        var options = _optionsMonitor.CurrentValue;
        var retryCount = Math.Max(options.RetryCount, 0);
        var retryDelay = Math.Max(options.RetryBaseDelayMilliseconds, 1);
        var executorLogger = _loggerFactory.CreateLogger<HttpRequestExecutor>();
        return new HttpRequestExecutor(httpClient, _uriBuilder, _headersApplier, _contentFactory, _responseReader, retryCount, retryDelay, executorLogger);
    }
}
