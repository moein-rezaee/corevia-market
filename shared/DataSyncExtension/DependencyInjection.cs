using DataSyncExtension.Abstractions;
using DataSyncExtension.Core;
using DataSyncExtension.Core.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DataSyncExtension;

public static class DependencyInjection
{
    public static IServiceCollection AddDataSyncExtension(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.Configure<DataSyncOptions>(configuration.GetSection("DataSync"));
        services.AddHostedService<DataSyncHostedService>();

        return services;
    }

    public static IServiceCollection AddDataSyncJob<TJob>(this IServiceCollection services)
        where TJob : class, IDataSyncJob
    {
        // Allow multiple job registrations of the same registration type
        // by adding concrete instances (IEnumerable<DataSyncJobRegistration> is resolved).
        services.AddSingleton(new DataSyncJobRegistration(typeof(TJob)));
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IDataSyncJob, TJob>());
        services.TryAddScoped<TJob>();
        return services;
    }
}
