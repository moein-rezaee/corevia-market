using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using CacheExtension.Abstractions;
using CacheExtension.Core;
using CacheExtension.Memory;
using CacheExtension.Redis;

namespace CacheExtension;

public static class DependencyInjection
{
    public static IServiceCollection AddCacheExtension(this IServiceCollection services, IConfiguration configuration)
    {
        // Memory cache is always available
        services.AddMemoryCache();

        // Bind default options
        var defaultOptions = new DefaultCacheOptions();
        configuration.GetSection("Cache").Bind(defaultOptions);
        services.Configure<DefaultCacheOptions>(opt =>
        {
            opt.DefaultProvider = configuration.GetValue<string>("Cache:DefaultProvider") ?? defaultOptions.DefaultProvider;
        });

        // Encryption options (env only)
        services.Configure<CacheEncryptionOptions>(opt =>
        {
            opt.Key = configuration["CACHE_ENCRYPTION_KEY"] ?? string.Empty;
        });
        services.AddSingleton<ICacheCrypto, CacheCrypto>();

        // Helper to expand ${ENV} placeholders (kept literal; env comes via configuration)
        static string? ExpandEnv(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        // Redis configuration (optional)
        var redisSection = configuration.GetSection("Cache:Providers:Redis");
        var redisOptions = new RedisOptions();
        redisSection.Bind(redisOptions);
        static string? Conf(IConfiguration cfg, string key) => cfg[key];
        // Consider configured if section exists or env short keys present
        var envRedisHost = Conf(configuration, "REDIS_HOST") ?? Conf(configuration, "Redis_Host");
        var envRedisPort = Conf(configuration, "REDIS_PORT") ?? Conf(configuration, "Redis_Port");
        var configuredDefaultProvider = (configuration.GetValue<string>("Cache:DefaultProvider") ?? defaultOptions.DefaultProvider).Trim();
        // Config-center values are loaded after service registration. When Redis is
        // selected as the default provider, register it eagerly with its safe local
        // defaults so EventBus reliability and pending-payment state do not silently
        // fall back to process-local memory during startup.
        var redisConfigured = redisSection.Exists()
            || !string.IsNullOrWhiteSpace(envRedisHost)
            || !string.IsNullOrWhiteSpace(envRedisPort)
            || string.Equals(configuredDefaultProvider, "Redis", StringComparison.OrdinalIgnoreCase);

        if (redisConfigured)
        {
            services.AddSingleton<IConnectionMultiplexer>(_ =>
            {
                var cfg = new ConfigurationOptions();
                var host = ExpandEnv(redisSection["Host"]);
                var portStr = ExpandEnv(redisSection["Port"]);
                host = string.IsNullOrWhiteSpace(host) ? (Conf(configuration, "REDIS_HOST") ?? Conf(configuration, "Redis_Host")) : host;
                portStr = string.IsNullOrWhiteSpace(portStr) ? (Conf(configuration, "REDIS_PORT") ?? Conf(configuration, "Redis_Port")) : portStr;
                var port = int.TryParse(portStr, out var p) ? p : redisOptions.Port;
                cfg.EndPoints.Add(host ?? redisOptions.Host, port);
                cfg.User = ExpandEnv(redisSection["Username"]) ?? Conf(configuration, "REDIS_USERNAME") ?? Conf(configuration, "Redis_User");
                cfg.Password = ExpandEnv(redisSection["Password"]) ?? Conf(configuration, "REDIS_PASSWORD") ?? Conf(configuration, "Redis_Password");
                return ConnectionMultiplexer.Connect(cfg);
            });

            services.Configure<RedisOptions>(opt =>
            {
                var host = ExpandEnv(redisSection["Host"]) ?? Conf(configuration, "REDIS_HOST") ?? Conf(configuration, "Redis_Host");
                var portStr = ExpandEnv(redisSection["Port"]) ?? Conf(configuration, "REDIS_PORT") ?? Conf(configuration, "Redis_Port");
                opt.Host = string.IsNullOrWhiteSpace(host) ? redisOptions.Host : host!;
                opt.Port = int.TryParse(portStr, out var p) ? p : redisOptions.Port;
                opt.Username = ExpandEnv(redisSection["Username"]) ?? Conf(configuration, "REDIS_USERNAME") ?? Conf(configuration, "Redis_User");
                opt.Password = ExpandEnv(redisSection["Password"]) ?? Conf(configuration, "REDIS_PASSWORD") ?? Conf(configuration, "Redis_Password");
                opt.InstanceName = ExpandEnv(redisSection["InstanceName"]);
            });
        }

        // Concrete services and factory
        services.AddScoped<MemoryCacheService>();
        if (redisConfigured)
            services.AddScoped<RedisCacheService>();

        services.AddScoped<ICacheServiceFactory, CacheServiceFactory>();
        services.AddScoped<ICacheSnapshotService, CacheSnapshotService>();

        // Default ICacheService binding
        var defaultProvider = configuredDefaultProvider;
        if (string.Equals(defaultProvider, "Redis", StringComparison.OrdinalIgnoreCase) && redisConfigured)
            services.AddScoped<ICacheService, RedisCacheService>();
        else
            services.AddScoped<ICacheService, MemoryCacheService>();

        return services;
    }
}
