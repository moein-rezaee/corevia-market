using ServiceDiscoveryExtension.Abstractions;

namespace ServiceDiscoveryExtension.Core;

public sealed class ServiceDiscoveryService(IServiceDiscoveryProviderFactory providerFactory) : IServiceDiscoveryService
{
    private readonly IServiceDiscoveryProviderFactory _providerFactory = providerFactory;

    public Task<ServiceEndpoint?> ResolveOneAsync(string serviceName, CancellationToken cancellationToken = default)
    {
        var provider = _providerFactory.GetDefault();
        return provider.ResolveOneAsync(serviceName, cancellationToken);
    }

    public Task<IReadOnlyCollection<ServiceEndpoint>> ResolveAllAsync(string serviceName, CancellationToken cancellationToken = default)
    {
        var provider = _providerFactory.GetDefault();
        return provider.ResolveAllAsync(serviceName, cancellationToken);
    }
}
