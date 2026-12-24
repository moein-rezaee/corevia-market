using BusinessIdExtension;
using BusinessIdExtension.Abstractions;
using CustomerService.Domain.Ports;
using CustomerService.Infrastructure.Sepidar;
using CustomerService.Infrastructure.SepidarDB;
using CustomerService.Infrastructure.SepidarRest;
using CustomerService.Infrastructure.SyncJobs;
using DataSyncExtension;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension;
using ProviderPolicyExtension.Abstractions;

namespace CustomerService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCustomerInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var providerType = configuration["ServiceProvider:DefaultProvider"] ?? "SepidarRest";
        if (providerType.Equals("SepidarDB", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSepidarDbProvider(configuration);
        }
        else
        {
            services.AddSepidarRestProvider(configuration);
        }

        // تنظیمات سرویس‌اختصاصی (CacheTtl, DivisionTypes)
        services.Configure<SepidarOptions>(options =>
        {
            configuration.GetSection("Sepidar").Bind(options);
            options.ProviderName = configuration["SEPIDAR_PROVIDER_NAME"] ?? options.ProviderName;
            options.CacheTtl ??= new SepidarCacheTtlOptions();
        });

        services.AddProviderPolicyExtension(configuration);
        services.AddBusinessIdExtension(configuration);

        services.AddScoped<IBusinessIdEncoder>(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<SepidarOptions>>().Value;
            var policy = sp.GetRequiredService<IProviderPolicy>();
            policy.EnsureProvider(opts.ProviderName);
            var factory = sp.GetRequiredService<IBusinessIdFactory>();
            return factory.Create(opts.ProviderName);
        });

        // Customer sync service and data sync jobs only needed for SepidarRest provider
        if (providerType.Equals("SepidarRest", StringComparison.OrdinalIgnoreCase))
        {
            services.AddScoped<ICustomerSyncService, CustomerSyncService>();
            services.AddDataSyncJob<CustomerCacheWarmupJob>();
            services.AddDataSyncJob<AdministrativeDivisionsWarmupJob>();
        }

        return services;
    }
}
