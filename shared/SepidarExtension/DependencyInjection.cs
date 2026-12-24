using HttpClientRestExtension.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SepidarExtension.Interfaces;
using SepidarExtension.Services;

namespace SepidarExtension;

public static class DependencyInjection
{
    public static IServiceCollection AddSepidarExtension(this IServiceCollection services, IConfiguration configuration)
    {
        if (services is null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        if (configuration is null)
        {
            throw new ArgumentNullException(nameof(configuration));
        }

        services.AddScoped<IIntegrationIdExtractor, IntegrationIdExtractor>();
        services.AddScoped<ISerialKeyDeriver, SerialKeyDeriver>();
        services.AddScoped<IPublicKeyProcessor, PublicKeyProcessor>();
        services.AddScoped<ISepidarClient, SepidarClient>();

        return services;
    }
}

