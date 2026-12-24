using ConfigCenterExtension.Abstractions;
using ConfigCenterExtension.Consul;
using ConfigCenterExtension.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ConfigCenterExtension;

public static class DependencyInjection
{
    public static IServiceCollection AddConfigCenterExtension(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ConfigCenterOptions>(configuration.GetSection("ConfigCenter"));

        services.PostConfigure<ConfigCenterOptions>(options =>
        {
            var addr = configuration["CONSUL_HTTP_ADDR"];
            if (!string.IsNullOrWhiteSpace(addr))
            {
                options.Consul.Address = addr;
            }

            var token = configuration["CONSUL_HTTP_TOKEN"];
            if (!string.IsNullOrWhiteSpace(token))
            {
                options.Consul.Token = token;
            }
        });

        services.AddHttpClient("ConfigCenter.Consul", (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<ConfigCenterOptions>>().Value;
            if (!string.IsNullOrWhiteSpace(options.Consul.Address))
            {
                client.BaseAddress = new Uri(options.Consul.Address);
            }

            client.Timeout = TimeSpan.FromSeconds(Math.Max(1, options.Consul.TimeoutSeconds));
        });

        services.AddSingleton<IConfigProvider>(sp =>
        {
            var client = sp.GetRequiredService<IHttpClientFactory>().CreateClient("ConfigCenter.Consul");
            var options = sp.GetRequiredService<IOptions<ConfigCenterOptions>>();
            return new ConsulConfigProvider(client, options);
        });

        services.AddSingleton<IConfigProviderFactory, ConfigProviderFactory>();
        services.AddSingleton<IConfigCenterService, ConfigCenterService>();

        return services;
    }

    public static IServiceCollection AddConfigCenterExtensionWithValidation(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddConfigCenterExtension(configuration);

        var consulAddress = configuration["CONSUL_HTTP_ADDR"] ?? configuration["ConfigCenter:Consul:Address"];
        if (string.IsNullOrWhiteSpace(consulAddress))
        {
            throw new InvalidOperationException(
                "Consul address is not configured. Set CONSUL_HTTP_ADDR or ConfigCenter:Consul:Address.");
        }

        return services;
    }
}
