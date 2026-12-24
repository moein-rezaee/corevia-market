using ServiceDiscoveryExtension.Abstractions;

namespace ServiceDiscoveryExtension.Core;

public sealed class ServiceDiscoveryProviderFactory(
    IEnumerable<IServiceDiscoveryProvider> providers,
    ServiceDiscoveryOptions options) : IServiceDiscoveryProviderFactory
{
    private readonly Dictionary<string, IServiceDiscoveryProvider> _providers = providers
        .ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);

    private readonly ServiceDiscoveryOptions _options = options;

    public IServiceDiscoveryProvider GetDefault() => Get(_options.DefaultProvider);

    public IServiceDiscoveryProvider Get(string providerName)
    {
        if (string.IsNullOrWhiteSpace(providerName))
        {
            throw new InvalidOperationException("ServiceDiscovery: provider name is empty.");
        }

        if (_providers.TryGetValue(providerName, out var provider))
        {
            return provider;
        }

        var known = _providers.Count == 0 ? "<none>" : string.Join(", ", _providers.Keys.OrderBy(x => x));
        throw new InvalidOperationException($"ServiceDiscovery: provider '{providerName}' is not registered. Known providers: {known}");
    }

    public IEnumerable<IServiceDiscoveryProvider> GetAll() => _providers.Values;
}
