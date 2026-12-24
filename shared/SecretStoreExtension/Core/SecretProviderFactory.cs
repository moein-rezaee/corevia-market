using Microsoft.Extensions.Options;
using SecretStoreExtension.Abstractions;

namespace SecretStoreExtension.Core;

public class SecretProviderFactory : ISecretProviderFactory
{
    private readonly SecretStoreOptions _options;
    private readonly Dictionary<string, ISecretProvider> _providers;

    public SecretProviderFactory(IOptions<SecretStoreOptions> options, IEnumerable<ISecretProvider> providers)
    {
        _options = options.Value;
        _providers = providers
            .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
    }

    public ISecretProvider GetDefault() => Get(_options.DefaultProvider);

    public ISecretProvider Get(string providerName)
    {
        if (_providers.TryGetValue(providerName, out var provider))
        {
            return provider;
        }

        throw new InvalidOperationException($"Secret provider '{providerName}' is not registered.");
    }

    public IEnumerable<ISecretProvider> GetAll() => _providers.Values;
}
