namespace HttpClientRestExtension.Core.Contracts;

internal interface IHttpResponseReader
{
    Task<string> ReadAsStringAsync(HttpResponseMessage response, CancellationToken ct);
}
