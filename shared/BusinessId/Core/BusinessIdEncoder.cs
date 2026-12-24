using BusinessIdExtension.Abstractions;

namespace BusinessIdExtension.Core;

internal sealed class BusinessIdEncoder : IBusinessIdEncoder
{
    public string ProviderName { get; }

    public BusinessIdEncoder(string providerName)
    {
        ProviderName = providerName;
    }

    public string ToBusinessId(string entity, int providerId)
        => BusinessIdGenerator.ToBusinessId(ProviderName, entity, providerId);

    public string ToBusinessId(string entity, string providerId)
        => int.TryParse(providerId, out var id)
            ? BusinessIdGenerator.ToBusinessId(ProviderName, entity, id)
            : BusinessIdGenerator.ToBusinessId(ProviderName, entity, 0);
}
