using ConfigLoaderExtension.Abstractions;
using ConfigCenterExtension;
using ConfigLoaderExtension.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SecretStoreExtension;

namespace ConfigLoaderExtension;

public static class DependencyInjection
{
    public static WebApplicationBuilder AddConfigLoaderExtension(this WebApplicationBuilder builder)
    {
        LoadMergedConfiguration(builder.Configuration);
        AddRuntimeProviderCacheRefresh(builder.Services, builder.Configuration);
        return builder;
    }

    public static IHostApplicationBuilder AddConfigLoaderExtension(this IHostApplicationBuilder builder)
    {
        LoadMergedConfiguration(builder.Configuration);
        AddRuntimeProviderCacheRefresh(builder.Services, builder.Configuration);
        return builder;
    }

    private static void LoadMergedConfiguration(IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddConfigCenterExtension(configuration);
        services.AddSecretStoreExtension(configuration);
        services.AddSingleton<IConfigurationKeyMapper, ConfigurationKeyMapper>();
        services.AddSingleton<IConfigurationBootstrapService, ConfigLoaderService>();

        using var provider = services.BuildServiceProvider();
        var bootstrap = provider.GetRequiredService<IConfigurationBootstrapService>();
        var merged = bootstrap.LoadMergedConfiguration(configuration);

        if (merged.Count > 0)
        {
            ((IConfigurationManager)configuration).AddInMemoryCollection(merged);
        }
    }

    // The refresh worker is created by the application's service provider,
    // not by the temporary provider used for bootstrap above.
    private static void AddRuntimeProviderCacheRefresh(IServiceCollection services, IConfiguration configuration)
    {
        services.AddConfigCenterExtension(configuration);
        services.AddSecretStoreExtension(configuration);
        services.AddHostedService<RuntimeProviderCacheRefreshService>();
    }
}
