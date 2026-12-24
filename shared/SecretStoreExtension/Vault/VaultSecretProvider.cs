using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SecretStoreExtension.Abstractions;
using SecretStoreExtension.Core;

namespace SecretStoreExtension.Vault;

public class VaultSecretProvider : ISecretProvider
{
    private readonly HttpClient _httpClient;
    private readonly SecretStoreOptions _options;

    public VaultSecretProvider(HttpClient httpClient, IOptions<SecretStoreOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public string Name => SecretProviderKind.Vault;

    public async Task<string?> GetSecretAsync(string path, string key, CancellationToken cancellationToken = default)
    {
        var secrets = await GetSecretsAsync(path, cancellationToken);
        return secrets.TryGetValue(key, out var value) ? value : null;
    }

    public async Task<IReadOnlyDictionary<string, string>> GetSecretsAsync(string path, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(HttpMethod.Get, BuildDataEndpoint(path));
        using var response = await _httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        if (!document.RootElement.TryGetProperty("data", out var dataElement) ||
            !dataElement.TryGetProperty("data", out var secretsElement) ||
            secretsElement.ValueKind != JsonValueKind.Object)
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var property in secretsElement.EnumerateObject())
        {
            result[property.Name] = property.Value.GetString() ?? string.Empty;
        }

        return result;
    }

    public async Task SetSecretsAsync(string path, IReadOnlyDictionary<string, string> secrets, CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            data = secrets
        };

        using var request = CreateRequest(HttpMethod.Post, BuildDataEndpoint(path));
        request.Content = JsonContent.Create(payload);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string endpoint)
    {
        var request = new HttpRequestMessage(method, endpoint);
        var token = ResolveToken();
        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.TryAddWithoutValidation("X-Vault-Token", token);
        }

        if (!string.IsNullOrWhiteSpace(_options.Vault.Namespace))
        {
            request.Headers.TryAddWithoutValidation("X-Vault-Namespace", _options.Vault.Namespace);
        }

        return request;
    }

    private string BuildDataEndpoint(string path)
    {
        var safePath = path.Trim('/');
        return $"/v1/{_options.Vault.Mount.Trim('/')}/data/{safePath}";
    }

    private string ResolveToken()
    {
        if (!string.IsNullOrWhiteSpace(_options.Vault.Token))
        {
            return _options.Vault.Token;
        }

        return Environment.GetEnvironmentVariable(_options.Vault.TokenEnvVar) ?? string.Empty;
    }
}
