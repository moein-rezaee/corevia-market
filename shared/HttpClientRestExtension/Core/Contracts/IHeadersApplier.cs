using System.Net.Http.Headers;

namespace HttpClientRestExtension.Core.Contracts;

internal interface IHeadersApplier
{
    void Apply(HttpRequestMessage request, IDictionary<string, string>? headers);
}
