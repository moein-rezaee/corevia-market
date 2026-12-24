using System.Linq;
using HttpClientRestExtension.Core.Contracts;

namespace HttpClientRestExtension.Core;

internal sealed class DefaultRequestUriBuilder : IRequestUriBuilder
{
    private readonly Uri? _baseAddress;

    public DefaultRequestUriBuilder(Uri? baseAddress)
    {
        _baseAddress = baseAddress;
    }

    public Uri Build(string path, IDictionary<string, string?>? query)
    {
        var targetUri = _baseAddress is null
            ? new Uri(path, UriKind.RelativeOrAbsolute)
            : new Uri(_baseAddress, path);

        var builder = new UriBuilder(targetUri);

        if (query is { Count: > 0 })
        {
            var queryPairs = query
                .Where(kv => !string.IsNullOrWhiteSpace(kv.Key) && kv.Value is not null)
                .Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value!)}");
            builder.Query = string.Join("&", queryPairs);
        }

        return builder.Uri;
    }
}
