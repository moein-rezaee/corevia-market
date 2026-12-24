using System.Text.Json;
using ConfigLoaderExtension.Abstractions;

namespace ConfigLoaderExtension.Core;

internal sealed class RuntimeProviderCache
{
    public int SchemaVersion { get; set; } = 1;
    public DateTimeOffset FetchedAtUtc { get; set; }
    public string ConfigPrefix { get; set; } = string.Empty;
    public Dictionary<string, string> ConfigValues { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public string SecretPath { get; set; } = string.Empty;
    public Dictionary<string, string> SecretValues { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public static RuntimeProviderCache? Load(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
        try
        {
            var cache = JsonSerializer.Deserialize<RuntimeProviderCache>(File.ReadAllText(path));
            if (cache is null || cache.SchemaVersion != 1) return null;
            cache.ConfigValues = new(cache.ConfigValues ?? new(), StringComparer.OrdinalIgnoreCase);
            cache.SecretValues = new(cache.SecretValues ?? new(), StringComparer.OrdinalIgnoreCase);
            return cache;
        }
        catch { return null; }
    }

    public void Save(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
        var temporary = $"{path}.{Environment.ProcessId}.{Guid.NewGuid():N}.tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = false }));
        File.Move(temporary, path, true);
    }

    public IDictionary<string, string?> ToMergedConfiguration(IConfigurationKeyMapper mapper)
    {
        var merged = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in ConfigValues)
        {
            var relative = ConfigLoaderService.ToRelativeConfigKey(pair.Key, ConfigPrefix);
            if (!string.IsNullOrWhiteSpace(relative)) merged[mapper.ToDotNetConfigurationKey(relative)] = pair.Value;
        }
        foreach (var pair in SecretValues)
        {
            merged[pair.Key] = pair.Value;
            foreach (var mapped in ConfigLoaderService.MapSecretConfigurationKeys(pair.Key)) merged[mapped] = pair.Value;
        }
        return merged;
    }
}
