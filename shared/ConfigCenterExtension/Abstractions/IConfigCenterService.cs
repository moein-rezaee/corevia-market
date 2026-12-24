namespace ConfigCenterExtension.Abstractions;

public interface IConfigCenterService
{
    Task<string?> GetValueAsync(string key, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, string>> GetByPrefixAsync(string prefix, CancellationToken cancellationToken = default);
}
