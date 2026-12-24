using DidarSyncService.Application.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DidarSyncService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddDidarSyncApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DidarSyncOptions>(configuration.GetSection(DidarSyncOptions.SectionName));
        services.Configure<DidarSyncDbOptions>(configuration.GetSection(DidarSyncDbOptions.SectionName));
        services.Configure<CatalogSyncOptions>(configuration.GetSection(CatalogSyncOptions.SectionName));
        services.Configure<DidarApiOptions>(configuration.GetSection(DidarApiOptions.SectionName));

        return services;
    }
}
