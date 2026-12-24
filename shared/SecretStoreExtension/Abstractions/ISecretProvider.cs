namespace SecretStoreExtension.Abstractions;

public interface ISecretProvider
{
    string Name { get; }

    Task<string?> GetSecretAsync(string path, string key, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, string>> GetSecretsAsync(string path, CancellationToken cancellationToken = default);

    Task SetSecretsAsync(string path, IReadOnlyDictionary<string, string> secrets, CancellationToken cancellationToken = default);
}
