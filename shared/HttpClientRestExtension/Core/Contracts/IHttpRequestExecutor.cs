namespace HttpClientRestExtension.Core.Contracts;

internal interface IHttpRequestExecutor
{
    Task<string> GetAsync(string path, IDictionary<string, string>? headers, IDictionary<string, string?>? query, CancellationToken ct);
    Task<string> PostAsync(string path, object? body, IDictionary<string, string>? headers, IDictionary<string, string?>? query, CancellationToken ct);
    Task<string> PutAsync(string path, object? body, IDictionary<string, string>? headers, IDictionary<string, string?>? query, CancellationToken ct);
    Task<string> PatchAsync(string path, object? body, IDictionary<string, string>? headers, IDictionary<string, string?>? query, CancellationToken ct);
    Task<string> DeleteAsync(string path, IDictionary<string, string>? headers, IDictionary<string, string?>? query, CancellationToken ct);
}
