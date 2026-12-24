using SecretStoreExtension.Abstractions;

namespace SecretStoreExtension.Core;

public class SecretStoreService : ISecretStoreService
{
    private readonly ISecretProviderFactory _providerFactory;

    public SecretStoreService(ISecretProviderFactory providerFactory)
    {
        _providerFactory = providerFactory;
    }

    public Task<string?> GetSecretAsync(string path, string key, CancellationToken cancellationToken = default)
    {
        return _providerFactory.GetDefault().GetSecretAsync(path, key, cancellationToken);
    }

    public Task<IReadOnlyDictionary<string, string>> GetSecretsAsync(string path, CancellationToken cancellationToken = default)
    {
        return _providerFactory.GetDefault().GetSecretsAsync(path, cancellationToken);
    }

    public Task SetSecretsAsync(string path, IReadOnlyDictionary<string, string> secrets, CancellationToken cancellationToken = default)
    {
        return _providerFactory.GetDefault().SetSecretsAsync(path, secrets, cancellationToken);
    }
}
