namespace ConfigCenterExtension.Abstractions;

public interface IConfigProviderFactory
{
    IConfigProvider GetDefault();

    IConfigProvider Get(string providerName);

    IEnumerable<IConfigProvider> GetAll();
}
