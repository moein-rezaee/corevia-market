using ConfigCenterExtension.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SecretStoreExtension.Abstractions;

namespace ConfigLoaderExtension.Core;

internal sealed class RuntimeProviderCacheRefreshService : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly IConfigCenterService _configCenter;
    private readonly ISecretStoreService _secretStore;
    private readonly ILogger<RuntimeProviderCacheRefreshService> _logger;

    public RuntimeProviderCacheRefreshService(
        IConfiguration configuration,
        IConfigCenterService configCenter,
        ISecretStoreService secretStore,
        ILogger<RuntimeProviderCacheRefreshService> logger)
    {
        _configuration = configuration;
        _configCenter = configCenter;
        _secretStore = secretStore;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try { await RefreshAsync(stoppingToken); }
            catch (Exception ex) { _logger.LogWarning(ex, "Provider cache refresh failed; the last local cache remains active."); }
        }
    }

    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        var cachePath = _configuration["COREVIA_RUNTIME_CACHE_PATH"];
        if (string.IsNullOrWhiteSpace(cachePath)) return;
        var configPrefix = _configuration["CONFIG_CENTER_PREFIX"]?.Trim('/') ?? string.Empty;
        var secretPath = _configuration["SECRET_STORE_PATH"]?.Trim('/') ?? string.Empty;
        if (configPrefix.Length == 0 || secretPath.Length == 0) return;

        var cache = RuntimeProviderCache.Load(cachePath) ?? new RuntimeProviderCache();
        var configValues = await _configCenter.GetByPrefixAsync(configPrefix, cancellationToken);
        var secrets = await _secretStore.GetSecretsAsync(secretPath, cancellationToken);
        cache.ConfigPrefix = configPrefix;
        cache.ConfigValues = new(configValues, StringComparer.OrdinalIgnoreCase);
        cache.SecretPath = secretPath;
        cache.SecretValues = new(secrets, StringComparer.OrdinalIgnoreCase);
        cache.FetchedAtUtc = DateTimeOffset.UtcNow;
        cache.Save(cachePath);
        _logger.LogInformation("Provider cache refreshed for {ConfigPrefix} and {SecretPath}.", configPrefix, secretPath);
    }
}
