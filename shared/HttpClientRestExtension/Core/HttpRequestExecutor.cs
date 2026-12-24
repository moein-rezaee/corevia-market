using System.Net;
using System.Net.Http.Json;
using HttpClientRestExtension.Core.Contracts;
using Microsoft.Extensions.Logging;

namespace HttpClientRestExtension.Core;

internal sealed class HttpRequestExecutor : IHttpRequestExecutor
{
    private readonly HttpClient _httpClient;
    private readonly IRequestUriBuilder _uriBuilder;
    private readonly IHeadersApplier _headersApplier;
    private readonly IHttpContentFactory _contentFactory;
    private readonly IHttpResponseReader _responseReader;
    private readonly ILogger<HttpRequestExecutor> _logger;
    private readonly int _retryCount;
    private readonly int _retryBaseDelayMilliseconds;

    public HttpRequestExecutor(
        HttpClient httpClient,
        IRequestUriBuilder uriBuilder,
        IHeadersApplier headersApplier,
        IHttpContentFactory contentFactory,
        IHttpResponseReader responseReader,
        int retryCount,
        int retryBaseDelayMilliseconds,
        ILogger<HttpRequestExecutor> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _uriBuilder = uriBuilder ?? throw new ArgumentNullException(nameof(uriBuilder));
        _headersApplier = headersApplier ?? throw new ArgumentNullException(nameof(headersApplier));
        _contentFactory = contentFactory ?? throw new ArgumentNullException(nameof(contentFactory));
        _responseReader = responseReader ?? throw new ArgumentNullException(nameof(responseReader));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _retryCount = Math.Max(retryCount, 0);
        _retryBaseDelayMilliseconds = Math.Max(retryBaseDelayMilliseconds, 1);
    }

    public Task<string> GetAsync(string path, IDictionary<string, string>? headers, IDictionary<string, string?>? query, CancellationToken ct)
        => SendAsync(() => new HttpRequestMessage(HttpMethod.Get, _uriBuilder.Build(path, query)), headers, ct);

    public Task<string> PostAsync(string path, object? body, IDictionary<string, string>? headers, IDictionary<string, string?>? query, CancellationToken ct)
        => SendWithBodyAsync(HttpMethod.Post, path, body, headers, query, ct);

    public Task<string> PutAsync(string path, object? body, IDictionary<string, string>? headers, IDictionary<string, string?>? query, CancellationToken ct)
        => SendWithBodyAsync(HttpMethod.Put, path, body, headers, query, ct);

    public Task<string> PatchAsync(string path, object? body, IDictionary<string, string>? headers, IDictionary<string, string?>? query, CancellationToken ct)
        => SendWithBodyAsync(HttpMethod.Patch, path, body, headers, query, ct);

    public Task<string> DeleteAsync(string path, IDictionary<string, string>? headers, IDictionary<string, string?>? query, CancellationToken ct)
        => SendAsync(() => new HttpRequestMessage(HttpMethod.Delete, _uriBuilder.Build(path, query)), headers, ct);

    private Task<string> SendWithBodyAsync(HttpMethod method, string path, object? body, IDictionary<string, string>? headers, IDictionary<string, string?>? query, CancellationToken ct)
        => SendAsync(() =>
        {
            var request = new HttpRequestMessage(method, _uriBuilder.Build(path, query))
            {
                Content = _contentFactory.CreateJson(body)
            };
            return request;
        }, headers, ct);

    private async Task<string> SendAsync(Func<HttpRequestMessage> requestFactory, IDictionary<string, string>? headers, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(requestFactory);
        Exception? lastException = null;
        var maxAttempts = _retryCount + 1;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            using var request = requestFactory();
            try
            {
                _headersApplier.Apply(request, headers);
                using var response = await _httpClient.SendAsync(request, ct).ConfigureAwait(false);
                return await _responseReader.ReadAsStringAsync(response, ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (ShouldRetry(ex, attempt, ct))
            {
                lastException = ex;
                await DelayBeforeRetryAsync(attempt, ct).ConfigureAwait(false);
            }
        }

        throw lastException ?? new InvalidOperationException("HTTP request failed after exhausting retries.");
    }

    private bool ShouldRetry(Exception exception, int attempt, CancellationToken ct)
    {
        if (attempt > _retryCount)
        {
            return false;
        }

        return exception switch
        {
            HttpRequestFailedException failed => ShouldRetryStatus(failed.StatusCode),
            // HttpClient timeout already consumed the configured window; retrying فقط زمان پاسخ را دو برابر می‌کند.
            TaskCanceledException => false,
            HttpRequestException => true,
            _ => false
        };
    }

    private static bool ShouldRetryStatus(HttpStatusCode? statusCode)
    {
        if (statusCode is null)
        {
            return false;
        }

        var numeric = (int)statusCode.Value;
        return statusCode == HttpStatusCode.RequestTimeout
               || statusCode == HttpStatusCode.TooManyRequests
               || numeric >= 500;
    }

    private Task DelayBeforeRetryAsync(int currentAttempt, CancellationToken ct)
    {
        var nextAttempt = currentAttempt + 1;
        var delay = TimeSpan.FromMilliseconds(_retryBaseDelayMilliseconds * currentAttempt);
        _logger.LogWarning(
            "Transient HTTP failure detected. Retrying attempt {Attempt}/{MaxAttempts} after {Delay}ms",
            nextAttempt,
            _retryCount + 1,
            (int)delay.TotalMilliseconds);
        return Task.Delay(delay, ct);
    }
}
