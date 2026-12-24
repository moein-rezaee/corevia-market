namespace HttpClientRestExtension.Abstractions;

public interface IHttpRestClient
{
    Task<string> GetAsync(string path, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default);
    Task<string> PostAsync(string path, object? body = null, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default);
    Task<string> PutAsync(string path, object? body = null, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default);
    Task<string> PatchAsync(string path, object? body = null, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default);
    Task<string> DeleteAsync(string path, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default);
}
