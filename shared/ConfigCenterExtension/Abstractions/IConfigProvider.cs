namespace ConfigCenterExtension.Abstractions;

public interface IConfigProvider
{
    string Name { get; }

    Task<string?> GetValueAsync(string key, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, string>> GetByPrefixAsync(string prefix, CancellationToken cancellationToken = default);
}
