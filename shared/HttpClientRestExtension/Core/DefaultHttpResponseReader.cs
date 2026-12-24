using System.Net;
using HttpClientRestExtension.Core.Contracts;
using Microsoft.Extensions.Logging;

namespace HttpClientRestExtension.Core;

internal sealed class DefaultHttpResponseReader : IHttpResponseReader
{
    private readonly ILogger<DefaultHttpResponseReader> _logger;

    public DefaultHttpResponseReader(ILogger<DefaultHttpResponseReader> logger)
    {
        _logger = logger;
    }

    public async Task<string> ReadAsStringAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response is null)
        {
            throw new ArgumentNullException(nameof(response));
        }

        var content = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("HTTP request failed with status {StatusCode} and body length {Length}", (int)response.StatusCode, content.Length);
            throw new HttpRequestFailedException(response.StatusCode, content);
        }

        return content;
    }
}
