using ConfigCenterExtension.Abstractions;

namespace ConfigCenterExtension.Core;

public class ConfigCenterService : IConfigCenterService
{
    private readonly IConfigProviderFactory _providerFactory;

    public ConfigCenterService(IConfigProviderFactory providerFactory)
    {
        _providerFactory = providerFactory;
    }

    public Task<string?> GetValueAsync(string key, CancellationToken cancellationToken = default)
    {
        return _providerFactory.GetDefault().GetValueAsync(key, cancellationToken);
    }

    public Task<IReadOnlyDictionary<string, string>> GetByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        return _providerFactory.GetDefault().GetByPrefixAsync(prefix, cancellationToken);
    }
}
