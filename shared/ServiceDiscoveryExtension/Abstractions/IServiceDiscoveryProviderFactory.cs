namespace ServiceDiscoveryExtension.Abstractions;

public interface IServiceDiscoveryProviderFactory
{
    IServiceDiscoveryProvider GetDefault();

    IServiceDiscoveryProvider Get(string providerName);

    IEnumerable<IServiceDiscoveryProvider> GetAll();
}
