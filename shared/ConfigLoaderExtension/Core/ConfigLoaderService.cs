using ConfigLoaderExtension.Abstractions;
using ConfigCenterExtension.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SecretStoreExtension.Abstractions;

namespace ConfigLoaderExtension.Core;

public class ConfigLoaderService : IConfigurationBootstrapService
{
    private readonly IConfigCenterService _configCenter;
    private readonly ISecretStoreService _secretStore;
    private readonly IConfigurationKeyMapper _keyMapper;
    private readonly ILogger<ConfigLoaderService> _logger;

    public ConfigLoaderService(
        IConfigCenterService configCenter,
        ISecretStoreService secretStore,
        IConfigurationKeyMapper keyMapper,
        ILogger<ConfigLoaderService> logger)
    {
        _configCenter = configCenter;
        _secretStore = secretStore;
        _keyMapper = keyMapper;
        _logger = logger;
    }

    public IDictionary<string, string?> LoadMergedConfiguration(IConfiguration configuration)
    {
        var merged = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var cachePath = configuration["COREVIA_RUNTIME_CACHE_PATH"];
        var cache = RuntimeProviderCache.Load(cachePath) ?? new RuntimeProviderCache();
        var configPrefix = RequireBootstrapValue(configuration, "CONFIG_CENTER_PREFIX");
        var secretPath = RequireBootstrapValue(configuration, "SECRET_STORE_PATH");
        var configLoaded = false;
        var secretsLoaded = false;

        try
        {
            var configValues = _configCenter.GetByPrefixAsync(configPrefix).GetAwaiter().GetResult();
            cache.ConfigPrefix = configPrefix;
            cache.ConfigValues = new(configValues, StringComparer.OrdinalIgnoreCase);
            configLoaded = true;
            foreach (var pair in configValues)
            {
                var relative = ToRelativeConfigKey(pair.Key, configPrefix);
                if (!string.IsNullOrWhiteSpace(relative))
                {
                    merged[_keyMapper.ToDotNetConfigurationKey(relative)] = pair.Value;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Config center bootstrap fallback activated. Using local appsettings/environment values for missing centralized config. Prefix: {ConfigPrefix}",
                configPrefix);
            if (cache.ConfigValues.Count > 0)
            {
                foreach (var pair in cache.ToMergedConfiguration(_keyMapper))
                    if (!merged.ContainsKey(pair.Key)) merged[pair.Key] = pair.Value;
            }
        }

        try
        {
            var secrets = _secretStore.GetSecretsAsync(secretPath).GetAwaiter().GetResult();
            cache.SecretPath = secretPath;
            cache.SecretValues = new(secrets, StringComparer.OrdinalIgnoreCase);
            secretsLoaded = true;
            foreach (var pair in secrets)
            {
                // An empty optional Vault value must not erase a valid local
                // fallback (for example the installer-managed localhost
                // callback endpoint). Keep the normal configuration-provider
                // precedence for non-empty secrets only.
                if (string.IsNullOrWhiteSpace(pair.Value))
                {
                    continue;
                }

                merged[pair.Key] = pair.Value;
                foreach (var mappedKey in MapSecretConfigurationKeys(pair.Key))
                {
                    merged[mappedKey] = pair.Value;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Secret store bootstrap fallback activated. Using the local provider cache for path: {SecretPath}", secretPath);
            if (cache.SecretValues.Count == 0)
                throw new InvalidOperationException($"Secret store bootstrap failed for path '{secretPath}' and no local provider cache is available.", ex);
            foreach (var pair in cache.ToMergedConfiguration(_keyMapper))
                if (!merged.ContainsKey(pair.Key)) merged[pair.Key] = pair.Value;
        }

        if (configLoaded || secretsLoaded)
        {
            cache.FetchedAtUtc = DateTimeOffset.UtcNow;
            cache.Save(cachePath);
        }

        return merged;
    }

    private static string RequireBootstrapValue(IConfiguration configuration, string key)
    {
        var value = configuration[key];
        if (!string.IsNullOrWhiteSpace(value))
        {
            return value.Trim('/');
        }

        throw new InvalidOperationException(
            $"{key} is required for ConfigLoaderExtension bootstrap. Set the service-scoped runtime value before calling AddConfigLoaderExtension.");
    }

    internal static string ToRelativeConfigKey(string key, string configPrefix)
    {
        var normalizedKey = key.Trim('/');
        var normalizedPrefix = configPrefix.Trim('/');

        if (normalizedKey.Equals(normalizedPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        if (normalizedKey.StartsWith(normalizedPrefix + "/", StringComparison.OrdinalIgnoreCase))
        {
            return normalizedKey[(normalizedPrefix.Length + 1)..];
        }

        var embeddedPrefix = "/" + normalizedPrefix + "/";
        var index = normalizedKey.IndexOf(embeddedPrefix, StringComparison.OrdinalIgnoreCase);
        if (index >= 0)
        {
            return normalizedKey[(index + embeddedPrefix.Length)..];
        }

        return normalizedKey;
    }

    internal static IEnumerable<string> MapSecretConfigurationKeys(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            yield break;
        }

        if (key.Contains("__", StringComparison.Ordinal))
        {
            yield return key.Replace("__", ":", StringComparison.Ordinal);
        }

        if (key.Equals("JWT_SECRET", StringComparison.OrdinalIgnoreCase))
        {
            yield return "Jwt:Secret";
        }
    }
}
