using ConfigCenterExtension.Abstractions;
using Microsoft.Extensions.Options;

namespace ConfigCenterExtension.Core;

public class ConfigProviderFactory : IConfigProviderFactory
{
    private readonly ConfigCenterOptions _options;
    private readonly Dictionary<string, IConfigProvider> _providers;

    public ConfigProviderFactory(IOptions<ConfigCenterOptions> options, IEnumerable<IConfigProvider> providers)
    {
        _options = options.Value;
        _providers = providers
            .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
    }

    public IConfigProvider GetDefault() => Get(_options.DefaultProvider);

    public IConfigProvider Get(string providerName)
    {
        if (_providers.TryGetValue(providerName, out var provider))
        {
            return provider;
        }

        throw new InvalidOperationException($"Config provider '{providerName}' is not registered.");
    }

    public IEnumerable<IConfigProvider> GetAll() => _providers.Values;
}
