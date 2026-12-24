using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ServiceDiscoveryExtension.Abstractions;
using ServiceDiscoveryExtension.Consul;
using ServiceDiscoveryExtension.Core;

namespace ServiceDiscoveryExtension;

public static class DependencyInjection
{
    public static IServiceCollection AddServiceDiscoveryExtension(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetSection("ServiceDiscovery");
        var options = section.Get<ServiceDiscoveryOptions>() ?? new ServiceDiscoveryOptions();

        // Reuse the shared runtime bootstrap contract when ServiceDiscovery:Consul:* is not explicitly provisioned.
        // This keeps discovery aligned with the same Consul address/token used by ConfigCenterExtension.
        if (string.IsNullOrWhiteSpace(section["Consul:Address"]))
        {
            var addr = configuration["CONSUL_HTTP_ADDR"];
            if (!string.IsNullOrWhiteSpace(addr))
            {
                options.Consul.Address = addr;
            }
        }

        if (string.IsNullOrWhiteSpace(section["Consul:Token"]))
        {
            var token = configuration["CONSUL_HTTP_TOKEN"];
            if (!string.IsNullOrWhiteSpace(token))
            {
                options.Consul.Token = token;
            }
        }

        services.AddSingleton(options);
        services.AddSingleton<IServiceDiscoveryProviderFactory, ServiceDiscoveryProviderFactory>();
        services.AddSingleton<IServiceDiscoveryService, ServiceDiscoveryService>();

        services.AddHttpClient<ConsulServiceDiscoveryProvider>(client =>
        {
            client.BaseAddress = new Uri(options.Consul.Address.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(options.Consul.TimeoutSeconds <= 0 ? 5 : options.Consul.TimeoutSeconds);
        });

        services.AddSingleton<IServiceDiscoveryProvider>(sp => sp.GetRequiredService<ConsulServiceDiscoveryProvider>());

        return services;
    }
}
