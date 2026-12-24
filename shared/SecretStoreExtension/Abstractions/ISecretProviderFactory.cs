namespace SecretStoreExtension.Abstractions;

public interface ISecretProviderFactory
{
    ISecretProvider GetDefault();

    ISecretProvider Get(string providerName);

    IEnumerable<ISecretProvider> GetAll();
}
