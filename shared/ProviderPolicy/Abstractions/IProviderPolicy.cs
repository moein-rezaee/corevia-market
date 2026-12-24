namespace ProviderPolicyExtension.Abstractions;

public interface IProviderPolicy
{
    void EnsureProvider(string providerName);
    void EnsureEntity(string providerName, string entityName);
}
