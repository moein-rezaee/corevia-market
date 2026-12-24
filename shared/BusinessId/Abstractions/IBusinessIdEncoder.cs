namespace BusinessIdExtension.Abstractions;

public interface IBusinessIdEncoder
{
    string ProviderName { get; }
    string ToBusinessId(string entity, int providerId);
    string ToBusinessId(string entity, string providerId);
}

