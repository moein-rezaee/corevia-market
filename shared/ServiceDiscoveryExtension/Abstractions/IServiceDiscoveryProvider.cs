using ServiceDiscoveryExtension.Core;

namespace ServiceDiscoveryExtension.Abstractions;

public interface IServiceDiscoveryProvider
{
    string Name { get; }

    Task<ServiceEndpoint?> ResolveOneAsync(string serviceName, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<ServiceEndpoint>> ResolveAllAsync(string serviceName, CancellationToken cancellationToken = default);
}
