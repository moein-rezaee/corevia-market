using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace CatalogService.Infrastructure.Media;

internal sealed class MinioObjectListClient
{
    private readonly HttpClient _http;
    private readonly MinioOptions _options;

    public MinioObjectListClient(HttpClient http, MinioOptions options)
    {
        _http = http;
        _options = options;
    }

    public async Task<IReadOnlyCollection<string>> ListKeysAsync(string prefix, CancellationToken cancellationToken)
    {
        var keys = new List<string>(capacity: 16);
        string? continuationToken = null;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var uri = BuildListUri(prefix, continuationToken);
            using var response = await _http.GetAsync(uri, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            var xml = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            var (pageKeys, nextToken, isTruncated) = ParseListResult(xml);

            keys.AddRange(pageKeys);

            if (!isTruncated || string.IsNullOrWhiteSpace(nextToken))
            {
                break;
            }

            continuationToken = nextToken;
        }

        return keys;
    }

    private Uri BuildListUri(string prefix, string? continuationToken)
    {
        var bucket = _options.Bucket.Trim('/').Trim();
        var encodedPrefix = Uri.EscapeDataString(prefix);

        var query = $"list-type=2&prefix={encodedPrefix}&max-keys=1000";
        if (!string.IsNullOrWhiteSpace(continuationToken))
        {
            query += $"&continuation-token={Uri.EscapeDataString(continuationToken)}";
        }

        var baseUrl = _options.InternalBaseUrl.Trim().TrimEnd('/') + "/";
        return new Uri($"{baseUrl}{bucket}?{query}", UriKind.Absolute);
    }

    private static (IReadOnlyCollection<string> Keys, string? NextToken, bool IsTruncated) ParseListResult(string xml)
    {
        var doc = XDocument.Parse(xml);
        var ns = doc.Root?.Name.Namespace ?? XNamespace.None;

        var keys = doc.Descendants(ns + "Contents")
            .Select(node => node.Element(ns + "Key")?.Value)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value!.Trim())
            .ToArray();

        var isTruncated = string.Equals(doc.Descendants(ns + "IsTruncated").FirstOrDefault()?.Value, "true", StringComparison.OrdinalIgnoreCase);
        var nextToken = doc.Descendants(ns + "NextContinuationToken").FirstOrDefault()?.Value?.Trim();

        return (keys, nextToken, isTruncated);
    }
}

