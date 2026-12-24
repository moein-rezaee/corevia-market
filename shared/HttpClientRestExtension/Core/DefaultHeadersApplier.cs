using HttpClientRestExtension.Core.Contracts;

namespace HttpClientRestExtension.Core;

internal sealed class DefaultHeadersApplier : IHeadersApplier
{
    private readonly IReadOnlyDictionary<string, string> _defaultHeaders;

    public DefaultHeadersApplier(IReadOnlyDictionary<string, string> defaultHeaders)
    {
        _defaultHeaders = defaultHeaders;
    }

    public void Apply(HttpRequestMessage request, IDictionary<string, string>? headers)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        ApplyHeaders(request, _defaultHeaders);
        ApplyHeaders(request, headers);
    }

    private static void ApplyHeaders(HttpRequestMessage request, IEnumerable<KeyValuePair<string, string>>? headers)
    {
        if (headers is null)
        {
            return;
        }

        foreach (var (key, value) in headers)
        {
            if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            if (!request.Headers.TryAddWithoutValidation(key, value))
            {
                request.Content ??= new StringContent(string.Empty);
                request.Content.Headers.TryAddWithoutValidation(key, value);
            }
        }
    }
}
